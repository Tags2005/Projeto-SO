using System;
using System.IO;

namespace Projeto_SO
{
    // Responsável pelo registro (log) de todos os eventos da simulação
    // Exibe os acontecimentos no console e salva a linha do tempo em arquivo de texto
    public class RegistradorLog
    {
        // Caminho/nome do arquivo de texto onde o log completo será gravado
        private readonly string caminhoFicheiro;

        // Construtor que define o arquivo de saída e limpa registros de execuções anteriores.
        public RegistradorLog(string caminhoArquivo = "simulacao_log.txt")
        {
            caminhoFicheiro = caminhoArquivo;

            // Limpa o arquivo de log anterior ao iniciar uma nova execução
            if (File.Exists(caminhoFicheiro))
            {
                File.Delete(caminhoFicheiro);
            }
        }

        // Formata e grava um evento da simulação simultaneamente no console e no arquivo de texto
        public void Registrar(int clock, string evento, string entidade, string mensagem)
        {
            string linhaLog = $"[{clock:D4}] [{evento}] [{entidade}] - {mensagem}";
            // Exibe a mensagem no console para acompanhamento em tempo rea
            Console.WriteLine(linhaLog);
            // Adiciona a linha ao final do arquivo de log físico
            File.AppendAllText(caminhoFicheiro, linhaLog + Environment.NewLine);
        }
    }
}