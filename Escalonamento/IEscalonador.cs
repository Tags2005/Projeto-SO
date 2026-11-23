using System;
using System.Collections.Generic;
using System.Text;
using Projeto_SO.Config_PCB;

namespace Projeto_SO.Escalonamento
{
    // Contrato que define a interface de um escalonador de threads
    // O núcleo da simulação adiciona threads prontas e pede a próxima a ser executada
    public interface IEscalonador
    {
        string Nome { get; }
        int Quantum { get; }
        int Quantidade { get; }
        bool TemThreadsProntas { get; }

        void AdicionarThread(TCB thread, int clockAtual);
        TCB? ProximaThread();
    }
}