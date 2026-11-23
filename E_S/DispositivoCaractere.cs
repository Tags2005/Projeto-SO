using Projeto_SO.E_S;
using System;
using System.Collections.Generic;
using System.Text;

namespace Projeto_SO.E_S
{
    // Dispositivo de caractere (ex: teclado, terminal), o tempo é proporcional a quantidade transferida
    public class DispositivoCaractere : DispositivoES
    {
        public override TipoDispositivo Tipo => TipoDispositivo.Caractere; // Dispositivo caractere

        public DispositivoCaractere(int idDispositivo, string nome, int tempoServicoBase)
            : base(idDispositivo, nome, tempoServicoBase)
        {
        }

        protected override int CalcularTempoServico(RequisicaoES requisicao) // regra de tempo de serviço para dispositivo de caractere
        {
            return TempoServicoBase * requisicao.Quantidade; // tempo proporcional a quantidade transferida
        }
    }
}