using Projeto_SO.Config_PCB;
using Projeto_SO.Escalonamento;
using System;
using System.Collections.Generic;
using System.Text;

namespace Projeto_SO.Escalonamento
{
    // First-Come, First-Served (ordem de chegada, sem preempção)
    public class EscalonadorFCFS : EscalonadorBase
    {
        private readonly Queue<TCB> fila = new Queue<TCB>(); // fila FIFO (primeiro a entrar, primeiro a sair)

        public override string Nome => "FCFS";

        public override int Quantidade => fila.Count;

        public override void AdicionarThread(TCB thread, int clockAtual)
        {
            thread.InstanteEntradaFilaProntos = clockAtual; // Carimba o clock
            fila.Enqueue(thread); // ou fila.Enqueue(thread, ...) no de Prioridades
        }

        public override TCB? ProximaThread()
        {
            return fila.Count > 0 ? fila.Dequeue() : null; // Remove e retorna a thread do início da fila
                                                           // null se a fila estiver vazia
        }
    }
}