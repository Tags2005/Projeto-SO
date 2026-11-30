using System;
using System.Collections.Generic;
using System.Linq;
using Projeto_SO.Config_PCB;
using Projeto_SO.Config_PCB.Enum;
using Projeto_SO.Config_PCB.EnumEstadoThread;
using Projeto_SO.E_S;
using Projeto_SO.Escalonamento;

namespace Projeto_SO
{
    public class NucleodeSimulacao
    {
        public int ClockAtual { get; private set; }
        public List<PCB> ListaProcessos { get; private set; }
        public TCB? ThreadEmExecucao { get; private set; }
        public int Semente { get; private set; }
        public Random GeradorAleatorio { get; private set; }

        public IEscalonador Escalonador { get; set; }
        public GerenciadorMemoria GerencMemoria { get; private set; }
        public GerenciadorES GerencES { get; private set; }
        public Projeto_SO.SistemaArquivos.SistemaArquivos SistemaArq { get; private set; }
        public RegistradorLog Log { get; private set; }
        public CalculadorMetricas Metricas { get; private set; }

        public int CustoTrocaContexto { get; set; } = 1;
        private int tempoTrocaContextoRestante = 0;
        private int quantumConsumidoAtual = 0;

        private PriorityQueue<TCB, int> filaBloqueadosMemoria = new PriorityQueue<TCB, int>();

        public NucleodeSimulacao(
            IEscalonador escalonador,
            GerenciadorMemoria gerencMemoria,
            int custoTrocaContexto = 1,
            int semente = 42)
        {
            ClockAtual = 0;
            ListaProcessos = new List<PCB>();
            Escalonador = escalonador;
            GerencMemoria = gerencMemoria;
            CustoTrocaContexto = custoTrocaContexto;
            Semente = semente;
            GeradorAleatorio = new Random(semente);

            Log = new RegistradorLog();
            Metricas = new CalculadorMetricas();

            GerencES = new GerenciadorES(Log, () => ClockAtual);
            SistemaArq = new Projeto_SO.SistemaArquivos.SistemaArquivos(Log, () => ClockAtual);

            GerencES.ThreadDesbloqueada += OnThreadDesbloqueadaES;
        }

        public void AlterarEstadoThread(TCB thread, EstadoThread novoEstado, string causa)
        {
            EstadoThread antigo = thread.Estado;
            thread.Estado = novoEstado;
            Log.Registrar(ClockAtual, "TRANSICAO_ESTADO", $"TCB {thread.IdThread}",
                $"Transição: {antigo} -> {novoEstado} (Causa: {causa})");
        }

        public void CarregarCargaTrabalho(string caminhoArquivo)
        {
            ListaProcessos = LeitorCargaTrabalho.Carregar(caminhoArquivo);
            Log.Registrar(ClockAtual, "CARGA", "SISTEMA", $"Carga de trabalho lida de: {caminhoArquivo}. Total de processos: {ListaProcessos.Count}");
        }

        public void Executar()
        {
            Log.Registrar(ClockAtual, "INICIO", "SISTEMA", $"Simulação iniciada com Escalonador [{Escalonador.Nome}]. Semente PRNG: {Semente}");

            while (ExistemTarefasPendentes())
            {
                // 1. Admitir novos processos e threads
                AdmitirNovasThreads();

                // 2. Avançar e contabilizar dispositivos de E/S
                foreach (var disp in GerencES.Dispositivos)
                {
                    if (disp.Ocupado)
                    {
                        Metricas.RegistrarUsoDispositivo(disp.Nome);
                    }
                }
                GerencES.Avancar();

                // 3. Verificar desbloqueios de faltas de página
                VerificarDesbloqueiosMemoria();

                // 4. Tratar sobrecarga da troca de contexto
                if (tempoTrocaContextoRestante > 0)
                {
                    tempoTrocaContextoRestante--;

                    if (tempoTrocaContextoRestante == 0 && ThreadEmExecucao != null)
                    {
                        Log.Registrar(ClockAtual, "TROCA_CONTEXTO_FIM", $"TCB {ThreadEmExecucao.IdThread}", "Sobrecarga de troca de contexto concluída. CPU pronta.");
                    }

                    AvisarClock(1);
                    continue;
                }

                // 5. Seleção da próxima thread pelo escalonador
                if (ThreadEmExecucao == null && Escalonador.TemThreadsProntas)
                {
                    ThreadEmExecucao = Escalonador.ProximaThread();

                    if (ThreadEmExecucao != null)
                    {
                        ThreadEmExecucao.RegistrarSaidaFilaProntos(ClockAtual);
                        AlterarEstadoThread(ThreadEmExecucao, EstadoThread.Executando, "Despacho do Escalonador");
                        quantumConsumidoAtual = 0;

                        if (!ThreadEmExecucao.InstantePrimeiraExecucao.HasValue)
                        {
                            ThreadEmExecucao.InstantePrimeiraExecucao = ClockAtual;
                        }

                        Metricas.RegistrarTrocaContexto(CustoTrocaContexto);
                        tempoTrocaContextoRestante = CustoTrocaContexto;

                        Log.Registrar(ClockAtual, "DESPACHO", $"TCB {ThreadEmExecucao.IdThread}", $"Thread assumiu a CPU (Processo {ThreadEmExecucao.IdProcesso}).");
                        Log.Registrar(ClockAtual, "TROCA_CONTEXTO_INI", $"TCB {ThreadEmExecucao.IdThread}", $"Iniciando sobrecarga de troca de contexto ({CustoTrocaContexto} ticks).");

                        if (tempoTrocaContextoRestante > 0)
                        {
                            tempoTrocaContextoRestante--;

                            if (tempoTrocaContextoRestante == 0)
                            {
                                Log.Registrar(ClockAtual, "TROCA_CONTEXTO_FIM", $"TCB {ThreadEmExecucao.IdThread}", "Sobrecarga de troca de contexto concluída.");
                            }

                            AvisarClock(1);
                            continue;
                        }
                    }
                }

                // 6. Execução das instruções na CPU
                if (ThreadEmExecucao != null)
                {
                    Metricas.RegistrarTickCpuUtil();

                    if (ThreadEmExecucao.Instrucoes.Count == 0)
                    {
                        FinalizarThreadAtual();
                        AvisarClock(1);
                        continue;
                    }

                    InstrucaoSimulada instr = ThreadEmExecucao.Instrucoes.Peek();

                    switch (instr.Tipo)
                    {
                        case TipoInstrucao.CPU:
                            instr.Valor--;
                            quantumConsumidoAtual++;

                            ThreadEmExecucao.AtualizarEstadoExecucao(instr);

                            if (instr.Valor <= 0)
                            {
                                ThreadEmExecucao.Instrucoes.Dequeue();
                            }
                            break;

                        case TipoInstrucao.ARQ:
                            try
                            {
                                switch (instr.AcaoArquivo)
                                {
                                    case "ABRIR":
                                        if (!string.IsNullOrEmpty(instr.CaminhoArquivo))
                                        {
                                            int fd = SistemaArq.Abrir(ThreadEmExecucao.ProcessoBase, instr.CaminhoArquivo);
                                            Log.Registrar(ClockAtual, "ARQ_EXEC", $"TCB {ThreadEmExecucao.IdThread}",
                                                $"Processo {ThreadEmExecucao.IdProcesso} abriu '{instr.CaminhoArquivo}' (fd {fd})");
                                        }
                                        ThreadEmExecucao.Instrucoes.Dequeue();
                                        quantumConsumidoAtual++;
                                        ThreadEmExecucao.AtualizarEstadoExecucao(instr);
                                        break;

                                    case "FECHAR":
                                        if (instr.DescriptorFd.HasValue)
                                        {
                                            SistemaArq.Fechar(ThreadEmExecucao.ProcessoBase, instr.DescriptorFd.Value);
                                            Log.Registrar(ClockAtual, "ARQ_EXEC", $"TCB {ThreadEmExecucao.IdThread}",
                                                $"Processo {ThreadEmExecucao.IdProcesso} fechou fd {instr.DescriptorFd.Value}");
                                        }
                                        ThreadEmExecucao.Instrucoes.Dequeue();
                                        quantumConsumidoAtual++;
                                        ThreadEmExecucao.AtualizarEstadoExecucao(instr);
                                        break;

                                    case "LER":
                                        if (instr.DescriptorFd.HasValue)
                                        {
                                            byte[] lidos = SistemaArq.Ler(ThreadEmExecucao.ProcessoBase, instr.DescriptorFd.Value, instr.Valor);
                                            Log.Registrar(ClockAtual, "ARQ_EXEC", $"TCB {ThreadEmExecucao.IdThread}",
                                                $"Processo {ThreadEmExecucao.IdProcesso} solicitou leitura de {lidos.Length} bytes do fd {instr.DescriptorFd.Value}");

                                            ThreadEmExecucao.Instrucoes.Dequeue();
                                            ThreadEmExecucao.AtualizarEstadoExecucao(instr);

                                            SolicitarES(idDispositivo: 1, quantidade: instr.Valor);
                                            AvisarClock(1);
                                            continue;
                                        }
                                        break;

                                    case "ESCREVER":
                                        if (instr.DescriptorFd.HasValue)
                                        {
                                            byte[] dadosSimulados = new byte[instr.Valor];
                                            int escritos = SistemaArq.Escrever(ThreadEmExecucao.ProcessoBase, instr.DescriptorFd.Value, dadosSimulados);
                                            Log.Registrar(ClockAtual, "ARQ_EXEC", $"TCB {ThreadEmExecucao.IdThread}",
                                                $"Processo {ThreadEmExecucao.IdProcesso} solicitou escrita de {escritos} bytes no fd {instr.DescriptorFd.Value}");

                                            ThreadEmExecucao.Instrucoes.Dequeue();
                                            ThreadEmExecucao.AtualizarEstadoExecucao(instr);

                                            SolicitarES(idDispositivo: 1, quantidade: instr.Valor);
                                            AvisarClock(1);
                                            continue;
                                        }
                                        break;
                                }
                            }
                            catch (Exception ex)
                            {
                                Log.Registrar(ClockAtual, "ERRO_ARQ", $"TCB {ThreadEmExecucao.IdThread}", $"Falha ao executar operação de arquivo: {ex.Message}");
                                ThreadEmExecucao.Instrucoes.Dequeue();
                            }
                            break;

                        case TipoInstrucao.MEMORIA:
                            bool hit = GerencMemoria.AcessarMemoria(ThreadEmExecucao.ProcessoBase, instr.Valor, ListaProcessos);
                            Metricas.RegistrarAcessoMemoria();

                            if (!hit)
                            {
                                Log.Registrar(ClockAtual, "FALTA_PAGINA", $"TCB {ThreadEmExecucao.IdThread}",
                                    $"Page Fault ao acessar endereço lógico {instr.Valor}.");

                                Metricas.RegistrarFaltaPagina();
                                ThreadEmExecucao.Instrucoes.Dequeue();
                                ThreadEmExecucao.AtualizarEstadoExecucao(instr);
                                BloquearThreadPorFaltaPagina(ThreadEmExecucao, GerencMemoria.TempoAtendimentoFaltaPagina);
                                AvisarClock(1);
                                continue;
                            }

                            quantumConsumidoAtual++;
                            ThreadEmExecucao.Instrucoes.Dequeue();
                            ThreadEmExecucao.AtualizarEstadoExecucao(instr);
                            break;

                        case TipoInstrucao.ES:
                            ThreadEmExecucao.Instrucoes.Dequeue();
                            int idDisp = instr.IdDispositivo ?? 1;

                            ThreadEmExecucao.AtualizarEstadoExecucao(instr);

                            if (instr.NaoBloqueante)
                            {
                                GerencES.SolicitarES(ThreadEmExecucao, idDisp, instr.Valor, naoBloqueante: true);
                            }
                            else
                            {
                                SolicitarES(idDisp, instr.Valor);
                                AvisarClock(1);
                                continue;
                            }
                            break;
                    }

                    // Finalização ou preempção por Quantum
                    if (ThreadEmExecucao != null && ThreadEmExecucao.Instrucoes.Count == 0)
                    {
                        FinalizarThreadAtual();
                    }
                    else if (ThreadEmExecucao != null && Escalonador.Quantum > 0 && quantumConsumidoAtual >= Escalonador.Quantum)
                    {
                        Log.Registrar(ClockAtual, "PREEMPCAO", $"TCB {ThreadEmExecucao.IdThread}", $"Quantum esgotado ({Escalonador.Quantum} ticks). Re-enfileirando.");

                        AlterarEstadoThread(ThreadEmExecucao, EstadoThread.Pronto, "Preempção por Quantum (Round Robin)");
                        Escalonador.AdicionarThread(ThreadEmExecucao, ClockAtual);

                        ThreadEmExecucao = null;
                        quantumConsumidoAtual = 0;
                    }
                }

                AvisarClock(1);
            }

            Log.Registrar(ClockAtual, "FIM", "SISTEMA", "Simulação concluída com sucesso.");
            Metricas.VisualizarRelatorio(ClockAtual);
        }

        private void FinalizarThreadAtual()
        {
            if (ThreadEmExecucao == null) return;

            AlterarEstadoThread(ThreadEmExecucao, EstadoThread.Finalizado, "Término de todas as instruções");
            Log.Registrar(ClockAtual, "FINALIZACAO", $"TCB {ThreadEmExecucao.IdThread}", "Thread concluiu todas as instruções.");

            int instanteChegada = ThreadEmExecucao.InstanteCriacao;
            int tempoRetorno = ClockAtual - instanteChegada;
            int tempoResposta = (ThreadEmExecucao.InstantePrimeiraExecucao ?? ClockAtual) - instanteChegada;
            int tempoEspera = ThreadEmExecucao.TempoTotalEspera;

            Metricas.RegistrarFinalizacaoThread(tempoRetorno, tempoEspera, tempoResposta);

            VerificarEFinalizarProcessoPai(ThreadEmExecucao.ProcessoBase);
            ThreadEmExecucao = null;
        }

        private void AdmitirNovasThreads()
        {
            foreach (var processo in ListaProcessos.OrderBy(p => p.IdProcesso))
            {
                if (processo.Estado == EstadoProcesso.Novo && processo.InstanteCriacao <= ClockAtual)
                {
                    processo.Estado = EstadoProcesso.Pronto;
                    Log.Registrar(ClockAtual, "CRIACAO", $"PCB {processo.IdProcesso}", "Processo admitido no sistema.");

                    foreach (var thread in processo.Threads.OrderBy(t => t.IdThread))
                    {
                        if (thread.Estado == EstadoThread.Novo)
                        {
                            thread.InstanteCriacao = ClockAtual;
                            AlterarEstadoThread(thread, EstadoThread.Pronto, "Admissão inicial no sistema");
                            Escalonador.AdicionarThread(thread, ClockAtual);
                        }
                    }
                }
            }
        }

        public void SolicitarES(int idDispositivo, int quantidade = 1)
        {
            if (ThreadEmExecucao == null) return;

            TCB threadParaBloquear = ThreadEmExecucao;
            ThreadEmExecucao = null;

            AlterarEstadoThread(threadParaBloquear, EstadoThread.Bloqueado, "Solicitação de E/S Bloqueante");
            GerencES.SolicitarES(threadParaBloquear, idDispositivo, quantidade);
        }

        private void OnThreadDesbloqueadaES(TCB thread)
        {
            if (thread.ProcessoBase.Estado != EstadoProcesso.Finalizado)
            {
                AlterarEstadoThread(thread, EstadoThread.Pronto, "Conclusão de Operação de E/S");
                Escalonador.AdicionarThread(thread, ClockAtual);
                Log.Registrar(ClockAtual, "DESBLOQUEIO_ES", $"TCB {thread.IdThread}", "Thread concluiu E/S e voltou para a fila de prontos.");
            }
        }

        private void BloquearThreadPorFaltaPagina(TCB thread, int tempoAtendimento)
        {
            AlterarEstadoThread(thread, EstadoThread.Bloqueado, "Falta de Página (Page Fault)");
            Log.Registrar(ClockAtual, "BLOQUEIO_PAG", $"TCB {thread.IdThread}", "Thread bloqueada aguardando transferência da página do disco.");

            int tempoDesbloqueio = ClockAtual + tempoAtendimento;
            filaBloqueadosMemoria.Enqueue(thread, tempoDesbloqueio);

            ThreadEmExecucao = null;
        }

        private void VerificarDesbloqueiosMemoria()
        {
            while (filaBloqueadosMemoria.Count > 0)
            {
                if (filaBloqueadosMemoria.TryPeek(out TCB? thread, out int tempoDesbloqueio))
                {
                    if (ClockAtual >= tempoDesbloqueio)
                    {
                        filaBloqueadosMemoria.Dequeue();

                        if (thread != null && thread.ProcessoBase.Estado != EstadoProcesso.Finalizado)
                        {
                            AlterarEstadoThread(thread, EstadoThread.Pronto, "Carregamento de Página Concluído");
                            Escalonador.AdicionarThread(thread, ClockAtual);

                            Log.Registrar(ClockAtual, "DESBLOQUEIO_PAG", $"TCB {thread.IdThread}", "Página carregada na RAM. Thread devolvida à fila de prontos.");
                        }
                    }
                    else
                    {
                        break;
                    }
                }
            }
        }

        private void VerificarEFinalizarProcessoPai(PCB processoPai)
        {
            if (processoPai != null && processoPai.Threads.Count > 0)
            {
                bool todasFinalizadas = processoPai.Threads.All(t => t.Estado == EstadoThread.Finalizado);
                if (todasFinalizadas && processoPai.Estado != EstadoProcesso.Finalizado)
                {
                    processoPai.Estado = EstadoProcesso.Finalizado;

                    foreach (var moldura in GerencMemoria.molduras)
                    {
                        if (moldura.IdProcessoDono == processoPai.IdProcesso)
                        {
                            if (moldura.IdPaginaAlocada.HasValue)
                            {
                                processoPai.TabelaPaginas.DesmapearPagina(moldura.IdPaginaAlocada.Value);
                            }
                            GerencMemoria.politicaSubstituicao.RemoverMoldura(moldura.IdMoldura);
                            moldura.Liberar();
                        }
                    }

                    var fdsAbertos = processoPai.TabelaArquivosAbertos.Keys.ToList();
                    foreach (int fd in fdsAbertos)
                    {
                        SistemaArq.Fechar(processoPai, fd);
                    }

                    Metricas.RegistrarProcessoConcluido();
                    Log.Registrar(ClockAtual, "FINALIZACAO", $"PCB {processoPai.IdProcesso}", "Processo encerrado (recursos totalmente liberados).");
                }
            }
        }

        private bool ExistemTarefasPendentes()
        {
            bool threadsAtivas = ListaProcessos.Any(p => p.Estado != EstadoProcesso.Finalizado);
            return threadsAtivas || Escalonador.TemThreadsProntas || ThreadEmExecucao != null || tempoTrocaContextoRestante > 0;
        }

        public void AvisarClock(int novosPassos = 1)
        {
            ClockAtual += novosPassos;
        }
    }
}