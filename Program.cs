using System;
using System.IO;
using Projeto_SO.Config_GerencMem;
using Projeto_SO.E_S;
using Projeto_SO.Escalonamento;

namespace Projeto_SO
{
    internal class Program
    {
        static int Main(string[] args)
        {
            try
            {
                Console.WriteLine("==============================================");
                Console.WriteLine("  SIMULADOR DIDÁTICO DE SISTEMA OPERACIONAL   ");
                Console.WriteLine("==============================================\n");

                // Valores padrão da simulação
                string caminhoCarga = "carga_mista.txt";
                string tipoEscalonador = "RR";
                int quantum = 3;
                int totalMolduras = 16;
                int tamanhoPagina = 4;
                int tempoAtendimentoFaltaPagina = 2;
                int custoTrocaContexto = 1;
                int tempoDisco = 3;
                int tempoTeclado = 1;
                int semente = 42;

                // Parser dos argumentos recebidos via CLI
                for (int i = 0; i < args.Length; i++)
                {
                    switch (args[i].ToLower())
                    {
                        case "-c":
                        case "--carga":
                            if (i + 1 < args.Length) caminhoCarga = args[++i];
                            else throw new ArgumentException("O parâmetro -c/--carga exige o caminho de um arquivo.");
                            break;
                        case "-e":
                        case "--escalonador":
                            if (i + 1 < args.Length) tipoEscalonador = args[++i].ToUpper();
                            else throw new ArgumentException("O parâmetro -e/--escalonador exige o tipo de algoritmo (RR, FCFS, PRIO).");
                            break;
                        case "-q":
                        case "--quantum":
                            if (i + 1 < args.Length && int.TryParse(args[++i], out int q) && q > 0)
                                quantum = q;
                            else
                                throw new ArgumentException("O valor do quantum (-q) deve ser um número inteiro maior que zero.");
                            break;
                        case "-m":
                        case "--molduras":
                            if (i + 1 < args.Length && int.TryParse(args[++i], out int m) && m > 0)
                                totalMolduras = m;
                            else
                                throw new ArgumentException("A quantidade de molduras (-m) deve ser um número inteiro maior que zero.");
                            break;
                        case "-p":
                        case "--tamanhopagina":
                            if (i + 1 < args.Length && int.TryParse(args[++i], out int p) && p > 0)
                                tamanhoPagina = p;
                            else
                                throw new ArgumentException("O tamanho da página (-p) deve ser um número inteiro maior que zero.");
                            break;
                        case "-t":
                        case "--trocacontexto":
                            if (i + 1 < args.Length && int.TryParse(args[++i], out int t) && t >= 0)
                                custoTrocaContexto = t;
                            else
                                throw new ArgumentException("O custo de troca de contexto (-t) deve ser um número não-negativo.");
                            break;
                        case "-td":
                        case "--tempo-disco":
                            if (i + 1 < args.Length && int.TryParse(args[++i], out int td) && td > 0)
                                tempoDisco = td;
                            else
                                throw new ArgumentException("O tempo de disco (-td) deve ser maior que zero.");
                            break;
                        case "-tk":
                        case "--tempo-teclado":
                            if (i + 1 < args.Length && int.TryParse(args[++i], out int tk) && tk > 0)
                                tempoTeclado = tk;
                            else
                                throw new ArgumentException("O tempo de teclado (-tk) deve ser maior que zero.");
                            break;
                        case "-s":
                        case "--semente":
                            if (i + 1 < args.Length && int.TryParse(args[++i], out int s))
                                semente = s;
                            else
                                throw new ArgumentException("A semente (-s) deve ser um número inteiro válido.");
                            break;
                        case "--help":
                        case "-h":
                            ExibirAjuda();
                            return 0;
                        default:
                            throw new ArgumentException($"Parâmetro desconhecido ou inválido: '{args[i]}'. Use --help para ver as opções.");
                    }
                }

                // Ponto 3: Validação estrita da existência do arquivo
                if (!File.Exists(caminhoCarga))
                {
                    throw new FileNotFoundException($"Arquivo de carga de trabalho '{caminhoCarga}' não existe no diretório informado.");
                }

                // 1. Instanciação da Política de Substituição e Gerenciador de Memória
                IPoliticaSubstituicaoPagina politicaMemoria = new PoliticaSubstituicaoFIFO();
                GerenciadorMemoria gerencMemoria = new GerenciadorMemoria(
                    totalMolduras: totalMolduras,
                    tamanhoPagina: tamanhoPagina,
                    tempoAtendimento: tempoAtendimentoFaltaPagina,
                    politica: politicaMemoria
                );

                // 2. Instanciação do Escalonador
                IEscalonador escalonador = tipoEscalonador switch
                {
                    "FCFS" => new EscalonadorFCFS(),
                    "PRIO" => new EscalonadorPrioridades(),
                    "RR" => new EscalonadorRoundRobin(quantum),
                    _ => throw new ArgumentException($"Algoritmo de escalonamento inválido: '{tipoEscalonador}'. Opções aceitas: RR, FCFS, PRIO.")
                };

                // 3. Instanciação do Núcleo da Simulação
                NucleodeSimulacao nucleo = new NucleodeSimulacao(
                    escalonador: escalonador,
                    gerencMemoria: gerencMemoria,
                    custoTrocaContexto: custoTrocaContexto,
                    semente: semente
                );

                // Registro no Log
                nucleo.Log.Registrar(
                    0,
                    "CONFIG",
                    "SISTEMA",
                    $"Configuração do Experimento -> Semente: {semente} | Carga: '{caminhoCarga}' | " +
                    $"Escalonador: {escalonador.Nome} (Quantum: {quantum}) | Molduras: {totalMolduras} | " +
                    $"Tam. Página: {tamanhoPagina}B | Troca Contexto: {custoTrocaContexto} ticks | " +
                    $"Tempo Disco: {tempoDisco} ticks | Tempo Teclado: {tempoTeclado} ticks"
                );

                // 4. Configuração dos Dispositivos de E/S
                nucleo.GerencES.RegistrarDispositivo(new DispositivoBloco(idDispositivo: 1, nome: "DiscoRigido", tempoServicoBase: tempoDisco));
                nucleo.GerencES.RegistrarDispositivo(new DispositivoCaractere(idDispositivo: 2, nome: "Teclado", tempoServicoBase: tempoTeclado));

                // 5. Configuração do Sistema de Arquivos
                nucleo.SistemaArq.CriarDiretorio("/docs");
                nucleo.SistemaArq.CriarDiretorio("/docs/sistema");
                nucleo.SistemaArq.Criar("/config.sys");
                nucleo.SistemaArq.Criar("/docs/sistema/Kernel.log");

                Console.WriteLine($"[CONFIG] Carga: {caminhoCarga} | Escalonador: {escalonador.Nome} (Quantum: {quantum}) | Semente: {semente} | Molduras: {totalMolduras} | Tam. Página: {tamanhoPagina}\n");

                // 6. Execução da Simulação
                nucleo.CarregarCargaTrabalho(caminhoCarga);
                nucleo.Executar();

                return 0;
            }
            catch (Exception ex)
            {
                // Ponto 3: Erros na CLI encerram imediatamente a execução informando a falha sem continuar silenciosamente
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"\n[ERRO DE EXECUÇÃO / PARÂMETRO CLI]: {ex.Message}");
                Console.ResetColor();
                return 1;
            }
        }

        private static void ExibirAjuda()
        {
            Console.WriteLine("Uso: Projeto_SO [opções]");
            Console.WriteLine("\nOpções:");
            Console.WriteLine("  -c, --carga <caminho>         Caminho do arquivo de carga de trabalho");
            Console.WriteLine("  -e, --escalonador <tipo>      Política de escalonamento: RR, FCFS, PRIO (Padrão: RR)");
            Console.WriteLine("  -q, --quantum <ticks>         Tamanho do quantum para Round Robin (Padrão: 3)");
            Console.WriteLine("  -m, --molduras <qtd>          Quantidade total de molduras na memória RAM (Padrão: 16)");
            Console.WriteLine("  -p, --tamanhopagina <bytes>   Tamanho da página/moldura em bytes (Padrão: 4)");
            Console.WriteLine("  -t, --trocacontexto <ticks>   Custo do overhead de troca de contexto (Padrão: 1)");
            Console.WriteLine("  -td, --tempo-disco <ticks>    Tempo base do dispositivo de bloco (Padrão: 3)");
            Console.WriteLine("  -tk, --tempo-teclado <ticks>  Tempo base do dispositivo de caractere (Padrão: 1)");
            Console.WriteLine("  -s, --semente <numero>        Semente aleatória para reprodutibilidade (Padrão: 42)");
        }
    }
}