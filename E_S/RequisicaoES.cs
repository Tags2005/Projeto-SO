using Projeto_SO.Config_PCB;

namespace Projeto_SO.E_S
{
    public class RequisicaoES
    {
        public TCB Thread { get; private set; }
        public int Quantidade { get; private set; }
        public int InstanteSolicitacao { get; private set; }
        public bool NaoBloqueante { get; private set; } // Flag para diferenciar a solicitação

        public RequisicaoES(TCB thread, int quantidade, int instanteSolicitacao, bool naoBloqueante = false)
        {
            Thread = thread;
            Quantidade = quantidade < 1 ? 1 : quantidade;
            InstanteSolicitacao = instanteSolicitacao;
            NaoBloqueante = naoBloqueante;
        }
    }
}