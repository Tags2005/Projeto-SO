# Simulador Didático de Sistema Operacional (.NET 10 / C#)

Simulador de Sistema Operacional orientado a eventos discretos, desenvolvido em C# sob o paradigma da **Orientação a Objetos** para a disciplina de **Sistemas Operacionais** (Prof. Maurício Acconcia Dias).

O programa reproduz, em ambiente controlado e determinístico por meio de um **clock lógico**, o ciclo de vida de processos e threads, o escalonamento de CPU, a gerência de memória paginada, operações de Entrada e Saída (E/S) e um sistema de arquivos hierárquico com alocação encadeada.

---

## Arquitetura do Sistema

A solução está estruturada em módulos com responsabilidades separadas entre mecanismos e políticas:

* **`NucleodeSimulacao`:** Coordena o avanço do `ClockAtual`, a admissão de processos, o despacho de threads, o custo de troca de contexto e a sincronização entre os subsistemas.
* **`PCB` e `TCB` (`Config_PCB`):** Representam os Blocos de Controle de Processos e Threads, mantendo estados (`Novo`, `Pronto`, `Executando`, `Bloqueado`, `Finalizado`), registradores simulados (`R0` a `R3`), pilha lógica, tabela de páginas e tabela local de descritores de arquivo.
* **`Escalonamento`:** Implementa políticas substituíveis sob a interface `IEscalonador`: `EscalonadorFCFS`, `EscalonadorRoundRobin` (preemptivo por quantum) e `EscalonadorPrioridades` (não-preemptivo, com desempate determinístico por ordem de chegada e ID).
* **`GerenciadorMemoria` (`Config_GerencMem`):** Modela paginação pura com páginas e molduras de tamanho fixo, tratando faltas de página (*Page Faults*) e substituição via `PoliticaSubstituicaoFIFO` (`IPoliticaSubstituicaoPagina`).
* **`GerenciadorES` (`E_S`):** Gerencia dispositivos de bloco (`DispositivoBloco` — Disco Rígido) e de caractere (`DispositivoCaractere` — Teclado) com filas próprias, suporte a operações bloqueantes e não-bloqueantes e interrupções simuladas por eventos.
* **`SistemaArquivos`:** Implementa árvore de diretórios a partir da raiz (`/`), metadados via `FCB`, descritores de arquivo abertos por processo (`fd`) e alocação encadeada sobre 1024 blocos simulados em disco.
* **`CalculadorMetricas` e `RegistradorLog`:** Registram a linha do tempo detalhada em `simulacao_log.txt` e consolidam os indicadores de desempenho ao término da execução.

---

## Requisitos e Dependências

* **SDK do .NET 10.0** (ou superior) e CLI `dotnet`.
* **Dependências Externas (NuGet):** Utilizadas exclusivamente no projeto de testes automatizados (`Projeto_SO.Tests`), sem interferência no núcleo do simulador:
  * `xunit.abstractions` (`2.0.3`), `xunit.assert` (`2.9.3`), `xunit.extensibility.core` (`2.9.3`) e `xunit.extensibility.execution` (`2.9.3`) — framework de testes unitários e de integração.

---

## Instalação, Compilação e Execução

### 1. Clonar o repositório e restaurar dependências
```bash
git clone https://github.com/Tags2005/Projeto-SO.git
cd Projeto-SO
dotnet restore
```

### 2. Compilar o projeto
```bash
dotnet build -c Release
```

### 3. Executar o simulador no terminal
```bash
# Execução padrão (Round Robin com quantum 3 e carga mista)
dotnet run -- -c carga_mista.txt -e RR -q 3

# Execução com Escalonador de Prioridades (Não-Preemptivo)
dotnet run -- -c carga_cpu.txt -e PRIO

# Execução com FCFS e parâmetros customizados de memória e dispositivos
dotnet run -- -c carga_es.txt -e FCFS -m 8 -p 4 -td 5
```

---

## Parâmetros da Linha de Comando (CLI)

| Parâmetro | Nome Completo | Descrição | Valor Padrão |
| :--- | :--- | :--- | :---: |
| `-c` | `--carga` | Caminho para o arquivo de carga de trabalho externa | `carga_mista.txt` |
| `-e` | `--escalonador` | Política de escalonamento (`FCFS`, `PRIO`, `RR`) | `RR` |
| `-q` | `--quantum` | Tamanho do quantum (em ticks) para Round Robin | `3` |
| `-m` | `--molduras` | Quantidade total de molduras na memória RAM | `16` |
| `-p` | `--tamanhopagina` | Tamanho da página/moldura em bytes | `4` |
| `-t` | `--trocacontexto` | Sobrecarga (em ticks) por troca de contexto | `1` |
| `-td` | `--tempo-disco` | Tempo base de serviço do dispositivo de bloco (Disco) | `3` |
| `-tk` | `--tempo-teclado` | Tempo base de serviço do dispositivo de caractere (Teclado) | `1` |
| `-s` | `--semente` | Semente aleatória para garantia de determinismo | `42` |
| `-h` | `--help` | Exibe a mensagem de ajuda com os parâmetros aceitos | `-` |

---

## Formato da Carga de Trabalho

As cargas são arquivos textuais externos validados pelo `LeitorCargaTrabalho`.

```text
# Declaração de Processo: PROCESSO <IdProcesso> <InstanteCriacao>
PROCESSO 1 0

# Declaração de Thread: THREAD <IdThread> <IdProcesso> <Prioridade>
THREAD 101 1 2

# Executa 3 ticks na CPU
INSTR CPU 3

# Acessa o endereço lógico 16 na memória (Paginação)
INSTR MEM 16

# Solicita E/S no Dispositivo 1 (Qtd: 2, NaoBloqueante: false)
INSTR ES 1 2 false

# Operações no Sistema de Arquivos (abrir, ler/escrever via fd e fechar)
INSTR ARQ ABRIR /config.sys
INSTR ARQ LER 3 10
INSTR ARQ FECHAR 3
```

### Cargas Incluídas no Repositório
* **`carga_cpu.txt` (CPU-Bound):** Processos com surtos longos de processamento para avaliação de escalonadores e quantum.
* **`carga_es.txt` (I/O-Bound):** Processos com operações frequentes nos dispositivos de bloco e caractere.
* **`carga_mista.txt` (Mixed-Bound):** Integra instruções de CPU, acesso à memória paginada, E/S e operações em arquivos.
* **`carga_verificacao.txt` (Verificação Manual):** Carga reduzida (2 processos / 2 threads) ideal para conferência passo a passo dos eventos no `simulacao_log.txt`.

---

## Testes Automatizados

O projeto possui uma suíte com **11 testes unitários e de integração** implementados em **xUnit** (`Projeto_SO.Tests/SimuladorTestes.cs`), cobrindo:

* **Escalonamento:** Ordenação FIFO no `FCFS`, preempção por quantum no `Round Robin` e ordenação determinística no `EscalonadorPrioridades`.
* **Gerenciamento de Memória:** Tradução de endereços na `TabelaPaginas`, ocorrência de *Page Fault*, alocação de molduras e substituição `FIFO`.
* **Entrada e Saída:** Bloqueio de threads, enfileiramento por dispositivo e desbloqueio via evento de interrupção.
* **Sistema de Arquivos e Integração:** Criação de diretórios/arquivos, abertura (`fd`), leitura/escrita com bloqueio em disco e fechamento.
* **Validação e Métricas:** Cálculo de taxas/tempos no `CalculadorMetricas` e rejeição de cargas com sintaxe inválida.

### Comando e Resultado Esperado
```bash
dotnet test
```

Resultado esperado: Compilação concluída sem erros e aprovação integral da suíte (Resumo do teste: total: 11; falhou: 0; bem-sucedido: 11; ignorado: 0).

---

## Métricas e Logs de Execução

Durante a simulação, cada evento é gravado em ordem cronológica no console e no arquivo `simulacao_log.txt`. Ao final da execução, o relatório estatístico apresenta:

* Tempo Total Simulado (ticks) e Throughput (processos/tick)
* Utilização da CPU (carga útil separada da sobrecarga de troca de contexto)
* Quantidade e tempo acumulado de Trocas de Contexto
* Tempo Médio de Retorno (*Turnaround*), Tempo Médio de Espera e Tempo Médio de Resposta
* Total de Acessos à Memória, Faltas de Página e Taxa de Faltas (%)
* Utilização percentual individual de cada dispositivo de E/S
