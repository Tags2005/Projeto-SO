using System.Collections.Generic;
using Projeto_SO;
using Projeto_SO.Config_GerencMem;
using Projeto_SO.Config_PCB;
using Projeto_SO.Config_PCB.Enum;
using Projeto_SO.Config_PCB.EnumEstadoThread;
using Projeto_SO.E_S;
using Projeto_SO.Escalonamento;
using Xunit;
using ClassSistemaArquivos = Projeto_SO.SistemaArquivos.SistemaArquivos;

namespace Projeto_SO.Tests
{
    public class SimuladorTestes
    {
        [Fact]
        public void Teste_EscalonadorFCFS_OrdemChegada()
        {
            var escalonador = new EscalonadorFCFS();
            var pcb = new PCB(1, 0);
            var t1 = new TCB(101, pcb);
            var t2 = new TCB(102, pcb);

            escalonador.AdicionarThread(t1, 0);
            escalonador.AdicionarThread(t2, 1);

            Assert.Equal(t1, escalonador.ProximaThread());
            Assert.Equal(t2, escalonador.ProximaThread());
        }

        [Fact]
        public void Teste_EscalonadorPrioridades_Ordenacao()
        {
            var escalonador = new EscalonadorPrioridades();
            var pcb = new PCB(1, 0);

            var tBaixa = new TCB(101, pcb, prioridade: 3);
            var tAlta = new TCB(102, pcb, prioridade: 1);

            escalonador.AdicionarThread(tBaixa, 0);
            escalonador.AdicionarThread(tAlta, 1);

            // A de menor valor numérico (maior prioridade) deve ser escolhida primeiro
            Assert.Equal(tAlta, escalonador.ProximaThread());
            Assert.Equal(tBaixa, escalonador.ProximaThread());
        }

        [Fact]
        public void Teste_EscalonadorRoundRobin_Quantum()
        {
            var escalonador = new EscalonadorRoundRobin(quantum: 2);
            Assert.Equal(2, escalonador.Quantum);

            var pcb = new PCB(1, 0);
            var t1 = new TCB(101, pcb);
            escalonador.AdicionarThread(t1, 0);

            Assert.True(escalonador.TemThreadsProntas);
            Assert.Equal(t1, escalonador.ProximaThread());
        }

        [Fact]
        public void Teste_GerenciadorMemoria_PageFault()
        {
            var politica = new PoliticaSubstituicaoFIFO();
            var gerencMemoria = new GerenciadorMemoria(totalMolduras: 2, tamanhoPagina: 4, tempoAtendimento: 2, politica: politica);
            var pcb = new PCB(1, 0);
            var listaProcessos = new List<PCB> { pcb };

            bool hitInicial = gerencMemoria.AcessarMemoria(pcb, 0, listaProcessos);
            Assert.False(hitInicial);

            bool hitAposCarregar = gerencMemoria.AcessarMemoria(pcb, 0, listaProcessos);
            Assert.True(hitAposCarregar);
        }

        [Fact]
        public void Teste_BloqueioEDesbloqueio_ES()
        {
            var gerencES = new GerenciadorES();
            var disp = new DispositivoBloco(1, "Disco", tempoServicoBase: 2);
            gerencES.RegistrarDispositivo(disp);

            var pcb = new PCB(1, 0);
            var thread = new TCB(101, pcb);

            bool desbloqueou = false;
            gerencES.ThreadDesbloqueada += t => desbloqueou = true;

            gerencES.SolicitarES(thread, idDispositivo: 1, quantidade: 1, naoBloqueante: false);
            Assert.Equal(EstadoThread.Bloqueado, thread.Estado);

            // Tick 1
            gerencES.Avancar();
            Assert.False(desbloqueou);

            // Tick 2 (Conclusão)
            gerencES.Avancar();
            Assert.True(desbloqueou);
            Assert.Equal(EstadoThread.Pronto, thread.Estado);
        }

        [Fact]
        public void Teste_CalculadorMetricas_Acumulo()
        {
            var metricas = new CalculadorMetricas();
            metricas.RegistrarAcessoMemoria();
            metricas.RegistrarFaltaPagina();
            metricas.RegistrarTickCpuUtil();

            Assert.Equal(1, metricas.TempoTotalAcessosMemoria);
            Assert.Equal(1, metricas.QuantidadeFaltasPaginas);
            Assert.Equal(1.0, metricas.ObterTaxaFaltaPagina());
            Assert.Equal(0.5, metricas.ObterUtilizacaoCpu(clockFinal: 2));
        }

        [Fact]
        public void Teste_SistemaArquivos_OperacoesBasicas()
        {
            var sistemaArq = new ClassSistemaArquivos();
            var pcb = new PCB(1, 0);

            sistemaArq.CriarDiretorio("/docs");
            sistemaArq.Criar("/docs/teste.txt");
            int fd = sistemaArq.Abrir(pcb, "/docs/teste.txt");

            Assert.True(pcb.TabelaArquivosAbertos.ContainsKey(fd));

            byte[] dados = new byte[] { 65, 66, 67 };
            sistemaArq.Escrever(pcb, fd, dados);

            pcb.TabelaArquivosAbertos[fd].Posicao = 0;
            byte[] lidos = sistemaArq.Ler(pcb, fd, 3);

            Assert.Equal(3, lidos.Length);

            sistemaArq.Fechar(pcb, fd);
            Assert.False(pcb.TabelaArquivosAbertos.ContainsKey(fd));
        }

        [Fact]
        public void Teste_TraducaoEndereço_TabelaPaginas()
        {
            var tabela = new TabelaPaginas();
            // Mapeia página virtual 0 para a moldura física 5
            tabela.MapearPagina(numeroPagina: 0, numeroMoldura: 5, presente: true);

            Assert.True(tabela.EstaPresente(0));
            Assert.Equal(5, tabela.ObterNumeroMoldura(0));

            // Desmapeia a página (simulando substituição/page fault)
            tabela.DesmapearPagina(0);
            Assert.False(tabela.EstaPresente(0));
            Assert.Equal(-1, tabela.ObterNumeroMoldura(0));
        }

        [Fact]
        public void Teste_TransicaoEstadoThread_Logica()
        {
            var pcb = new PCB(1, 0);
            var t1 = new TCB(101, pcb);

            Assert.Equal(EstadoThread.Novo, t1.Estado);

            t1.Estado = EstadoThread.Pronto;
            Assert.Equal(EstadoThread.Pronto, t1.Estado);

            t1.Estado = EstadoThread.Executando;
            Assert.Equal(EstadoThread.Executando, t1.Estado);
        }

        [Fact]
        public void Teste_InstrucaoArquivo_BloqueiaThreadPorES()
        {
            var escalonador = new EscalonadorFCFS();
            var politicaMem = new PoliticaSubstituicaoFIFO();
            var gerencMem = new GerenciadorMemoria(16, 4, 2, politicaMem);
            var nucleo = new NucleodeSimulacao(escalonador, gerencMem);

            // Registra dispositivo de bloco (Disco Rígido - ID 1)
            nucleo.GerencES.RegistrarDispositivo(new DispositivoBloco(1, "DiscoRigido", tempoServicoBase: 3));

            // Prepara arquivo no sistema de arquivos
            nucleo.SistemaArq.Criar("/teste.txt");

            var pcb = new PCB(1, 0);
            int fd = nucleo.SistemaArq.Abrir(pcb, "/teste.txt");

            var thread = new TCB(101, pcb);
            thread.Instrucoes.Enqueue(new InstrucaoSimulada
            {
                Tipo = TipoInstrucao.ARQ,
                AcaoArquivo = "LER",
                DescriptorFd = fd,
                Valor = 10
            });

            nucleo.ListaProcessos.Add(pcb);

            // Executa um tick para processar a instrução ARQ LER
            nucleo.Executar();

            // A thread deve ter passado pelo estado bloqueado e concluído após os ticks do disco
            Assert.Equal(EstadoThread.Finalizado, thread.Estado);
        }

        [Fact]
        public void Teste_LeitorCargaTrabalho_LançaExceçãoComCargaInvalida()
        {
            // Cria um arquivo temporário com sintaxe incorreta
            string caminhoTemp = "carga_invalida_temp.txt";
            File.WriteAllLines(caminhoTemp, new string[]
            {
        "PROCESSO 1 0",
        "SINTAXE_INVALIDA 999 111", // Linha com formato incorreto
            });

            try
            {
                Assert.Throws<InvalidDataException>(() => LeitorCargaTrabalho.Carregar(caminhoTemp));
            }
            finally
            {
                if (File.Exists(caminhoTemp))
                {
                    File.Delete(caminhoTemp);
                }
            }
        }

    }
}