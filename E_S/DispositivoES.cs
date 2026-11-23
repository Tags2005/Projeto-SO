using Projeto_SO.E_S;
using System;
using System.Collections.Generic;
using System.Text;

namespace Projeto_SO.E_S
{
    // Classe base abstrata de um dispositivo de E/S simulado, com fila própria de requisições
    //  DispositivoBloco e DispositivoCaractere definem o tempo de serviço
    public abstract class DispositivoES
    {
        public int IdDispositivo { get; private set; }
        public string Nome { get; private set; } // Ex: teclado, disco, etc.

        //Tempo base em unidades de clock
        public int TempoServicoBase { get; private set; }

        // Classe do dispositivo
        public abstract TipoDispositivo Tipo { get; }

        private readonly Queue<RequisicaoES> filaRequisicoes = new Queue<RequisicaoES>(); // fila de pedidos esperando atendimento

        public RequisicaoES? RequisicaoAtual { get; private set; } // pedido sendo atendido agora (null = dispositivo livre)
        public int TempoRestante { get; private set; } // tempo que falta para o fim da requisição

        public bool Ocupado => RequisicaoAtual != null; // pedido em atendimento ou não
        public int TamanhoFila => filaRequisicoes.Count; // quantos pedidos em fila

        // Interrupção simulada: disparada quando uma requisição termina
        public event Action<DispositivoES, RequisicaoES>? InterrupcaoGerada;
        protected DispositivoES(int idDispositivo, string nome, int tempoServicoBase)
        {
            if (tempoServicoBase <= 0)
            {
                throw new ArgumentException("O tempo de serviço deve ser maior que zero.", nameof(tempoServicoBase));
            }

            IdDispositivo = idDispositivo;
            Nome = nome;
            TempoServicoBase = tempoServicoBase;
        }

        // Calcula o tempo de serviço para a requisição atual, considerando a quantidade de blocos ou caracteres
        protected abstract int CalcularTempoServico(RequisicaoES requisicao);

        // Coloca a requisição na fila do dispositivo
        public void Enfileirar(RequisicaoES requisicao) // recebe novo pedido
        {
            filaRequisicoes.Enqueue(requisicao); // adiciona ao fim da fila
        }

        // Avança o dispositivo em um tick de clock
        // Retorna a requisição concluída neste tick (ou null)
        public RequisicaoES? Avancar()
        {
            if (RequisicaoAtual == null && filaRequisicoes.Count > 0) // está livre e há pedidos na fila
            {
                RequisicaoAtual = filaRequisicoes.Dequeue(); // escolhe primeiro pedido da fila
                TempoRestante = CalcularTempoServico(RequisicaoAtual); // calcula o tempo de serviço para a requisição atual
            }

            if (RequisicaoAtual == null) // não há requisição em andamento e a fila está vazia
            {
                return null;
            }

            TempoRestante--; // decrementa o tempo restante da requisição atual

            if (TempoRestante <= 0)
            {
                RequisicaoES concluida = RequisicaoAtual; // pedido finalizado
                RequisicaoAtual = null; //Libera dispositivo
                TempoRestante = 0;

                // Interrupção simulada

                InterrupcaoGerada?.Invoke(this, concluida);
                return concluida; // devolve a requisição concluída
            }

            return null; // requisição ainda em andamento
        }
    }
}