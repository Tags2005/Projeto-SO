using System;
using System.Collections.Generic;
using System.Linq;

namespace Projeto_SO
{
    // Módulo estatístico da simulação. Acumula contadores e calcula métricas de desempenho
    // conforme exigido pela especificação (Tabela da Seção 9).
    public class CalculadorMetricas
    {
        // Contadores Globais
        public int TempoTotalAcessosMemoria { get; private set; }
        public int TempoSobrecargaTrocaContexto { get; private set; }
        public int QuantidadeFaltasPaginas { get; private set; }
        public int QuantidadeTrocaContextos { get; private set; }
        public int TicksCpuCargaUtil { get; private set; }
        public int ProcessosConcluidos { get; private set; }

        // Mapeamento de utilização por dispositivo: Nome -> Ticks Ocupado
        private Dictionary<string, int> ticksUsoDispositivos = new Dictionary<string, int>();

        // Listas para métricas individuais
        private List<int> temposRetorno = new List<int>();
        private List<int> temposEspera = new List<int>();
        private List<int> temposResposta = new List<int>();

        public void RegistrarFaltaPagina() => QuantidadeFaltasPaginas++;
        public void RegistrarAcessoMemoria() => TempoTotalAcessosMemoria++;
        public void RegistrarTickCpuUtil() => TicksCpuCargaUtil++;
        public void RegistrarProcessoConcluido() => ProcessosConcluidos++;

        public void RegistrarTrocaContexto(int custoContexto)
        {
            QuantidadeTrocaContextos++;
            TempoSobrecargaTrocaContexto += custoContexto;
        }

        public void RegistrarUsoDispositivo(string nomeDispositivo)
        {
            if (!ticksUsoDispositivos.ContainsKey(nomeDispositivo))
            {
                ticksUsoDispositivos[nomeDispositivo] = 0;
            }
            ticksUsoDispositivos[nomeDispositivo]++;
        }

        public void RegistrarFinalizacaoThread(int tempoRetorno, int tempoEspera, int tempoResposta)
        {
            temposRetorno.Add(tempoRetorno);
            temposEspera.Add(tempoEspera);
            temposResposta.Add(tempoResposta);
        }

        // Métricas Calculadas
        public double ObterTempoMedioRetorno() => temposRetorno.Count > 0 ? temposRetorno.Average() : 0.0;
        public double ObterTempoMedioEspera() => temposEspera.Count > 0 ? temposEspera.Average() : 0.0;
        public double ObterTempoMedioResposta() => temposResposta.Count > 0 ? temposResposta.Average() : 0.0;

        public double ObterTaxaFaltaPagina()
        {
            return TempoTotalAcessosMemoria > 0
                ? (double)QuantidadeFaltasPaginas / TempoTotalAcessosMemoria
                : 0.0;
        }

        public double ObterUtilizacaoCpu(int clockFinal)
        {
            return clockFinal > 0 ? (double)TicksCpuCargaUtil / clockFinal : 0.0;
        }

        public double ObterThroughput(int clockFinal)
        {
            return clockFinal > 0 ? (double)ProcessosConcluidos / clockFinal : 0.0;
        }

        public void VisualizarRelatorio(int clockFinal)
        {
            Console.WriteLine("\n===============================================");
            Console.WriteLine("          RELATÓRIO FINAL DE MÉTRICAS          ");
            Console.WriteLine("===============================================");
            Console.WriteLine($"Tempo Total Simulado: {clockFinal} ticks");
            Console.WriteLine($"Processos Concluídos: {ProcessosConcluidos}");
            Console.WriteLine($"Throughput: {ObterThroughput(clockFinal):F4} proc/tick");
            Console.WriteLine("-----------------------------------------------");
            Console.WriteLine($"Utilização da CPU (Carga Útil): {ObterUtilizacaoCpu(clockFinal):P2}");
            Console.WriteLine($"Trocas de Contexto: {QuantidadeTrocaContextos} (Sobrecarga: {TempoSobrecargaTrocaContexto} ticks)");
            Console.WriteLine("-----------------------------------------------");
            Console.WriteLine($"Tempo Médio de Retorno: {ObterTempoMedioRetorno():F2} ticks");
            Console.WriteLine($"Tempo Médio de Espera:  {ObterTempoMedioEspera():F2} ticks");
            Console.WriteLine($"Tempo Médio de Resposta:{ObterTempoMedioResposta():F2} ticks");
            Console.WriteLine("-----------------------------------------------");
            Console.WriteLine($"Acessos à Memória: {TempoTotalAcessosMemoria}");
            Console.WriteLine($"Faltas de Página:  {QuantidadeFaltasPaginas} (Taxa: {ObterTaxaFaltaPagina():P2})");
            Console.WriteLine("-----------------------------------------------");
            Console.WriteLine("Utilização dos Dispositivos de E/S:");
            foreach (var kvp in ticksUsoDispositivos)
            {
                double taxa = clockFinal > 0 ? (double)kvp.Value / clockFinal : 0.0;
                Console.WriteLine($"  - {kvp.Key}: {kvp.Value} ticks ({taxa:P2})");
            }
            Console.WriteLine("===============================================\n");
        }
    }
}