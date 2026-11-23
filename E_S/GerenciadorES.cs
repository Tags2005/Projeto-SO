using System;
using System.Collections.Generic;
using Projeto_SO.Config_PCB;
using Projeto_SO.Config_PCB.Enum;
using Projeto_SO.Config_PCB.EnumEstadoThread;

namespace Projeto_SO.E_S
{
    // Gerencia os dispositivos de E/S: registro, filas, bloqueio das threads solicitantes
    // e o tratamento de interrupções simuladas por evento.
    public class GerenciadorES
    {
        private readonly Dictionary<int, DispositivoES> dispositivos = new Dictionary<int, DispositivoES>();
        private readonly RegistradorLog? log;
        private readonly Func<int> obterClock;

        // Evento disparado para o núcleo quando uma operação bloqueante termina
        public event Action<TCB>? ThreadDesbloqueada;

        public IReadOnlyCollection<DispositivoES> Dispositivos => dispositivos.Values;

        public GerenciadorES(RegistradorLog? log = null, Func<int>? obterClock = null)
        {
            this.log = log;
            this.obterClock = obterClock ?? (() => 0);
        }

        public void RegistrarDispositivo(DispositivoES dispositivo)
        {
            if (dispositivos.ContainsKey(dispositivo.IdDispositivo))
            {
                throw new ArgumentException($"Já existe um dispositivo registrado com ID {dispositivo.IdDispositivo}.");
            }

            dispositivo.InterrupcaoGerada += TratarInterrupcao;
            dispositivos[dispositivo.IdDispositivo] = dispositivo;
        }

        public void SolicitarES(TCB thread, int idDispositivo, int quantidade = 1, bool naoBloqueante = false)
        {
            if (!dispositivos.TryGetValue(idDispositivo, out DispositivoES? dispositivo))
            {
                throw new KeyNotFoundException($"Dispositivo de E/S com ID {idDispositivo} não foi encontrado.");
            }

            if (!naoBloqueante)
            {
                thread.Estado = EstadoThread.Bloqueado;
            }

            dispositivo.Enfileirar(new RequisicaoES(thread, quantidade, obterClock(), naoBloqueante));

            string tipoES = naoBloqueante ? "Não-Bloqueante" : "Bloqueante";
            log?.Registrar(obterClock(), "SOLICITACAO_ES", $"TCB {thread.IdThread}",
                $"Solicitou E/S {tipoES} no dispositivo '{dispositivo.Nome}' (Quantidade: {quantidade}).");
        }

        private void TratarInterrupcao(DispositivoES dispositivo, RequisicaoES requisicao)
        {
            log?.Registrar(obterClock(), "INTERRUPCAO_ES", $"DISP {dispositivo.Nome}",
                $"Interrupção de Hardware: Concluída E/S ({dispositivo.Tipo}) para TCB {requisicao.Thread.IdThread} - Quantidade: {requisicao.Quantidade}.");

            if (!requisicao.NaoBloqueante)
            {
                requisicao.Thread.Estado = EstadoThread.Pronto;
                ThreadDesbloqueada?.Invoke(requisicao.Thread);
            }
            else
            {
                // Notificação assíncrona tratada puramente via evento/log, sem polling/espera ativa
                log?.Registrar(obterClock(), "ES_NAO_BLOQ_CONCLUIDA", $"TCB {requisicao.Thread.IdThread}",
                    $"Operação não-bloqueante no dispositivo '{dispositivo.Nome}' concluída assincronamente.");
            }
        }

        public void Avancar()
        {
            foreach (DispositivoES dispositivo in dispositivos.Values)
            {
                dispositivo.Avancar();
            }
        }
    }
}