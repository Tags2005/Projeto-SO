# Simulador de Sistema Operacional (.NET 10 / C#)

Este projeto se trata de um simulador de Sistema Operacional orientado a eventos discretos, desenvolvido como requisito prático para a disciplina de **Sistemas Operacionais (SO)**

O simulador reproduz a evolução e o gerenciamento de processos e threads, o escalonamento de CPU, a gerência de memória paginada, operações de Entrada e Saída (E/S) e uma estrutura hierárquica de sistema de arquivos em um ambiente controlado por um **clock lógico**.

---

## Arquitetura do Sistema

O desenvolvimento baseia-se no paradigma da **Orientação a Objetos** em C#, adotando arquitetura modular para separação clara de responsabilidades:

* `NucleodeSimulacao`: Coordenador central do ciclo de execução, manipulando o clock lógico, administrando processos e gerenciando o ciclo de vida das threads.
* `PCB` / `TCB`: Representação dos Blocos de Controle de Processos e Threads, mantendo estados, registradores simulados (`R0` a `R3`), pilha lógica e tabelas de recursos.
* `Escalonador` (Módulo): Implementa políticas de escalonamento substituíveis sob a interface `IEscalonador` (`FCFS`, `EscalonadorPrioridades` e `EscalonadorRoundRobin`).
* `GerenciadorMemoria`: Simula a memória RAM física (molduras) e o espaço de endereçamento lógico por **Paginação**, tratando *Page Faults* e aplicando substituição via `PoliticaSubstituicaoFIFO`.
* `GerenciadorES`: Controla dispositivos de E/S (`DispositivoBloco` para Disco e `DispositivoCaractere` para Teclado) com filas próprias e interrupções simuladas por eventos.
* `SistemaArquivos`: Gerencia a estrutura de diretórios, FCBs, tabela de arquivos abertos e descritores de arquivo (`fd`), utilizando alocação de blocos encadeada simulada em disco.
* `CalculadorMetricas`: Coleta dados estatísticos e calcula os tempos e taxas operacionais ao final da execução.

---

## Requisitos e Pré-requisitos

* SDK do .NET 10.0 ou superior (Compatível com .NET 8+)
* Compilador de C# / CLI do .NET (`dotnet`).

---

## Compilação e Execução

### 1. Clonar o repositório

git clone [https://github.com/Tags2005/Projeto-SO.git](https://github.com/Tags2005/Projeto-SO.git)
cd Projeto-SO	

## Compilação 

Inserir no terminal:

`dotnet build -c Release`

## Execuções no simulador

# Execução padrão (Round Robin com quantum 3 e carga mista)
`dotnet run -- -c carga_mista.txt -e RR -q 3`

# Execução com Escalonador de Prioridades
`dotnet run -- -c carga_cpu.txt -e PRIO`

# Execução com FCFS e parâmetros customizados de memória/dispositivos
`dotnet run -- -c carga_es.txt -e FCFS -m 8 -p 4 -td 5`

## CLI

O programa aceita os seguintes parâmetros de configuração via CLI:

`Parâmetro`     `Nome Completo`         `Descrição`                                                    `Valor padrão`
  -c                --carga             Caminho para o arquivo de carga de trabalho externa.            carga_mista.txt

  -e                --escalonador       Tipo de escalonador a ser utilizado (FCFS, PRIO, RR).           RR      

  -q                --quantum           Quantum de tempo para o escalonador Round Robin.                3   

  -m                --molduras          Quantidade de molduras de memória física (RAM).                 16
  
  -p               --tamanhopaginas     Tamanho da página/moldura em bytes                              4

  -t              --trocacontexto     Overhead de tempo (ticks) por Troca de Contexto.                  1
  
  -td             --tempo-disco        Tempo base de serviço do Dispositivo de Bloco (Disco).           3
  
  -tk            --tempo-teclado      Tempo base de serviço do Dispositivo de Caractere (Teclado).      1
  
  -s              --semente           Semente (seed) aleatória para garantia de determinismo.           42

  -h             --help              Exibe a ajuda com os parâmetros disponíveis.                       -



## Formato da Carga de Trabalho

 As cargas de trabalho são arquivos de texto externos que definem a criação de processos, threads e a sequência de instruções a serem executadas.

# Declaração de Processo: PROCESSO <IdProcesso> <InstanteCriacao>
PROCESSO 1 0

# Declaração de Thread: THREAD <IdThread> <IdProcesso> <Prioridade>
THREAD 101 1 2

# Instruções: INSTR <TIPO> <PARÂMETROS>
INSTR CPU 3                         # Executa 3 ticks na CPU
INSTR MEM 16                        # Acessa o endereço lógico 16 na memória (Paginação)
INSTR ES 1 2 false                  # Solicita E/S no Disp. 1 (Qtd: 2, Bloqueante: false)
INSTR ARQ ABRIR /config.sys         # Abre o arquivo no Sistema de Arquivos
INSTR ARQ LER 3 10                  # Lê 10 bytes do descritor de arquivo fd 3
INSTR ARQ FECHAR 3                  # Fecha o descritor fd 3
 


 # As cargas de trabalho incluídas no projeto são:  

**carga_cpu.txt:** Carga de trabalho com foco em CPU, contendo processos e threads com instruções de CPU e memória.  (CPU - bound)
**carga_es.txt:** Carga de trabalho com foco em E/S, contendo processos e threads com instruções de E/S e operações de arquivo.  (I/O - bound)
**carga_mista.txt:** Carga de trabalho mista, contendo processos e threads com instruções de CPU, memória e E/S.  (Mixed - bound)    

O projeto contém uma suíte de testes unitários e de integração desenvolvida com xUnit.
Para executar os testes, utilize o comando:

`dotnet test`

## Testes Automatizados

Análises nos testes:

**Escalonamento:** Validação de ordem de chegada no FCFS, preempção por quantum no Round Robin e ordenação no Escalonador de Prioridades.
**Gerenciamento de Memória:** Ocorrência e tratamento de Page Fault, alocação de molduras e substituição FIFO.
**Entrada e Saída:** Bloqueio de threads, enfileiramento e desbloqueio via interrupção de hardware.
**Sistema de Arquivos:** Operações de criação, abertura (fd), leitura/escrita e fechamento.
**Validação de CLI e Cargas:** Tratamento de sintaxe incorreta e parâmetros inválidos na CLI.

## Dependências e Testes Unitários (xUnit)

O projeto utiliza **.NET 10.0** (`net10.0`) e os seguintes pacotes NuGet para os testes unitários em `SimuladorTestes.cs`:

| Pacote | Versão |
| :--- | :--- |
| `xunit.abstractions` | `2.0.3` |
| `xunit.assert` | `2.9.3` |
| `xunit.extensibility.core` | `2.9.3` |
| `xunit.extensibility.execution` | `2.9.3` |

### Como restaurar e executar os testes

Para baixar automaticamente as dependências acima e executar a suíte de testes via CLI:

```powershell
dotnet restore
dotnet test

## Métricas e Logs de Execução
Durante a simulação, cada evento é registrado no arquivo `simulacao_log.txt` acompanhado pelo respectivo timestamp em clock lógico. 
Ao término da simulação, o sistema exibe o relatório estatístico consolidado:

`Tempo Médio de Retorno (Turnaround)`
`Tempo Médio de Espera`
`Tempo Médio de Resposta`
`Taxa e Quantidade de Faltas de Página (Page Faults)`
`Porcentagem de Utilização da CPU (Carga útil vs. Overhead)`
`Utilização percentual por dispositivo de E/S`
`Vazão (Throughput) de processos`
`Contagem de Trocas de Contexto e Sobrecarga Acumulad`

