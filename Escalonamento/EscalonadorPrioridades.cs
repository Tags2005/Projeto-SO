using Projeto_SO.Config_PCB;
using Projeto_SO.Escalonamento;
using System.Collections.Generic;

namespace Projeto_SO.Escalonamento
{
    public class EscalonadorPrioridades : EscalonadorBase
    {
        // Chave da fila: (Prioridade, ordem de chegada, ID da Thread) -- desempate totalmente determinístico
        private readonly PriorityQueue<TCB, (int Prioridade, long Ordem, int IdThread)> fila =
            new PriorityQueue<TCB, (int Prioridade, long Ordem, int IdThread)>();

        private long contadorChegada = 0;

        public override string Nome => "Prioridades (Não-Preemptivo)";

        public override int Quantidade => fila.Count;

        public override void AdicionarThread(TCB thread, int clockAtual)
        {
            thread.InstanteEntradaFilaProntos = clockAtual;
            fila.Enqueue(thread, (thread.Prioridade, contadorChegada++, thread.IdThread));
        }

        public override TCB? ProximaThread()
        {
            return fila.Count > 0 ? fila.Dequeue() : null;
        }
    }
}