using System.Collections.Generic;
using Projeto_SO.Config_PCB.Enum;
using Projeto_SO.Config_PCB.EnumEstadoThread;

namespace Projeto_SO.Config_PCB
{
    public class TCB
    {
        public int IdThread { get; private set; }
        public int IdProcesso { get; private set; }
        public PCB ProcessoBase { get; private set; }
        public EstadoThread Estado { get; set; }
        public Queue<InstrucaoSimulada> Instrucoes { get; private set; }
        public int? InstantePrimeiraExecucao { get; set; } = null;
        public int ContadorPrograma { get; set; }
        public int Prioridade { get; set; }
        public RegistradoresSimulados Registradores { get; private set; }
        public Stack<int> PilhaLogica { get; private set; } = new Stack<int>();

        // Controle de tempo de espera e estatísticas
        public int InstanteEntradaFilaProntos { get; set; } = 0;
        public int TempoTotalEspera { get; private set; } = 0;
        public int InstanteCriacao { get; set; }

        public TCB(int idThread, PCB processoBase, int prioridade = 0)
        {
            IdThread = idThread;
            ProcessoBase = processoBase;
            IdProcesso = processoBase.IdProcesso;
            Estado = EstadoThread.Novo;
            Instrucoes = new Queue<InstrucaoSimulada>();
            ContadorPrograma = 0;
            Prioridade = prioridade;
            Registradores = new RegistradoresSimulados();

            processoBase.Threads.Add(this);
        }

        public void RegistrarSaidaFilaProntos(int clockAtual)
        {
            TempoTotalEspera += (clockAtual - InstanteEntradaFilaProntos);
        }

        // Atualização dos registradores simulados (R0 a R3) e pilha lógica
        public void AtualizarEstadoExecucao(InstrucaoSimulada instrucao)
        {
            ContadorPrograma++;

            Registradores.Registradores["R0"] = ContadorPrograma;
            Registradores.Registradores["R1"] = (int)instrucao.Tipo;
            Registradores.Registradores["R2"] = Prioridade;
            Registradores.Registradores["R3"] = instrucao.Valor;

            PilhaLogica.Push(instrucao.Valor);
            if (PilhaLogica.Count > 10)
            {
                PilhaLogica.Pop();
            }
        }
    }
}