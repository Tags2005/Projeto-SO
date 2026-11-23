using System;
using System.Collections.Generic;
using System.IO;
using Projeto_SO.Config_PCB;

namespace Projeto_SO.SistemaArquivos
{
    public class SistemaArquivos
    {
        public Diretorio Raiz { get; private set; }
        private readonly RegistradorLog? log;
        private readonly Func<int> obterClock;
        private int proximoIdArquivo = 1;

        // Simulação da tabela de blocos do Disco (Alocação Encadeada)
        private readonly BlocoDisco[] discoSimulado;
        public const int TOTAL_BLOCOS_DISCO = 1024;

        public SistemaArquivos(RegistradorLog? log = null, Func<int>? obterClock = null)
        {
            this.log = log;
            this.obterClock = obterClock ?? (() => 0);
            Raiz = new Diretorio("/");

            // Inicializa o Disco Físico Simulado
            discoSimulado = new BlocoDisco[TOTAL_BLOCOS_DISCO];
            for (int i = 0; i < TOTAL_BLOCOS_DISCO; i++)
            {
                discoSimulado[i] = new BlocoDisco(i);
            }
        }

        public Diretorio CriarDiretorio(string caminho)
        {
            string[] partes = NormalizarCaminho(caminho);
            if (partes.Length == 0)
            {
                throw new InvalidOperationException("Não é possível criar a raiz.");
            }

            Diretorio atual = Raiz;
            for (int i = 0; i < partes.Length; i++)
            {
                string nomeSegmento = partes[i];

                if (!atual.Subdiretorios.TryGetValue(nomeSegmento, out Diretorio? proximo))
                {
                    proximo = new Diretorio(nomeSegmento, atual);
                    atual.Subdiretorios[nomeSegmento] = proximo;

                    log?.Registrar(obterClock(), "DIR_CRIAR", "SISTEMA", $"Diretório '{proximo.ObterCaminhoAbsoluto()}' criado.");
                }

                atual = proximo;
            }

            return atual;
        }

        public List<string> ListarConteudo(string caminho = "/")
        {
            Diretorio dir = NavegarParaDiretorio(caminho);
            List<string> itens = new List<string>();

            foreach (var sub in dir.Subdiretorios.Keys)
            {
                itens.Add($"[DIR]  {sub}");
            }

            foreach (var arq in dir.Arquivos.Values)
            {
                itens.Add($"[ARQ]  {arq.Nome} ({arq.Tamanho} bytes, {arq.QuantidadeBlocos} bloco(s) encadeado(s) - Bloco Inicial: {arq.PrimeirolBlocoId})");
            }

            log?.Registrar(obterClock(), "DIR_LISTAR", "SISTEMA", $"Listou conteúdo de '{dir.ObterCaminhoAbsoluto()}': {itens.Count} item(ns).");
            return itens;
        }

        public FCB Criar(string caminho)
        {
            (Diretorio pai, string nomeArquivo) = ObterDiretorioPaiENome(caminho);

            if (pai.Arquivos.ContainsKey(nomeArquivo))
            {
                throw new IOException($"O arquivo '{nomeArquivo}' já existe em '{pai.ObterCaminhoAbsoluto()}'.");
            }

            FCB fcb = new FCB(proximoIdArquivo++, nomeArquivo, obterClock());

            // Aloca o primeiro bloco no disco simulado
            int blocoInicial = EncontrarBlocoLivreDisco();
            discoSimulado[blocoInicial].Ocupado = true;
            fcb.MapearBlocoEncadeado(blocoInicial);

            pai.Arquivos[nomeArquivo] = fcb;

            log?.Registrar(obterClock(), "ARQ_CRIAR", $"FCB {fcb.IdArquivo}", $"Arquivo '{nomeArquivo}' criado em '{pai.ObterCaminhoAbsoluto()}' (Bloco Disco: {blocoInicial}).");
            return fcb;
        }

        public int Abrir(PCB processo, string caminho)
        {
            FCB fcb = ObterArquivo(caminho);

            int fd = 3;
            while (processo.TabelaArquivosAbertos.ContainsKey(fd))
            {
                fd++;
            }

            processo.TabelaArquivosAbertos[fd] = new DescritorArquivo(fcb);
            fcb.RegistrarAbertura(obterClock());

            log?.Registrar(obterClock(), "ARQ_ABRIR", $"PCB {processo.IdProcesso}", $"Arquivo '{fcb.Nome}' aberto (fd {fd}).");
            return fd;
        }

        public byte[] Ler(PCB processo, int fd, int quantidade)
        {
            DescritorArquivo descritor = ObterDescritor(processo, fd);

            byte[] resultado = descritor.Arquivo.Ler(descritor.Posicao, quantidade, obterClock());
            descritor.Posicao += resultado.Length;

            log?.Registrar(obterClock(), "ARQ_LER", $"PCB {processo.IdProcesso}", $"Leu {resultado.Length} byte(s) de '{descritor.Arquivo.Nome}' (fd {fd}).");
            return resultado;
        }

        public int Escrever(PCB processo, int fd, byte[] dados)
        {
            DescritorArquivo descritor = ObterDescritor(processo, fd);

            int escritos = descritor.Arquivo.Escrever(descritor.Posicao, dados, obterClock());
            descritor.Posicao += escritos;

            // Atualiza o encadeamento de blocos no disco de acordo com o crescimento do arquivo
            AtualizarEncadeamentoBlocosDisco(descritor.Arquivo);

            log?.Registrar(obterClock(), "ARQ_ESCREVER", $"PCB {processo.IdProcesso}", $"Escreveu {escritos} byte(s) em '{descritor.Arquivo.Nome}' (fd {fd}).");
            return escritos;
        }

        public void Fechar(PCB processo, int fd)
        {
            DescritorArquivo descritor = ObterDescritor(processo, fd);

            processo.TabelaArquivosAbertos.Remove(fd);
            descritor.Arquivo.RegistrarFechamento();

            log?.Registrar(obterClock(), "ARQ_FECHAR", $"PCB {processo.IdProcesso}", $"Arquivo '{descritor.Arquivo.Nome}' fechado (fd {fd}).");
        }

        public void Remover(string caminho)
        {
            (Diretorio pai, string nomeArquivo) = ObterDiretorioPaiENome(caminho);

            if (!pai.Arquivos.TryGetValue(nomeArquivo, out FCB? fcb))
            {
                throw new FileNotFoundException($"Arquivo '{nomeArquivo}' não encontrado.");
            }

            if (fcb.EstaAberto)
            {
                throw new IOException($"O arquivo '{nomeArquivo}' está aberto e não pode ser removido.");
            }

            // Libera a cadeia de blocos alocados no disco
            foreach (int idBloco in fcb.BlocosAlocados)
            {
                discoSimulado[idBloco].Ocupado = false;
                discoSimulado[idBloco].ProximoBlocoId = -1;
            }

            pai.Arquivos.Remove(nomeArquivo);
            log?.Registrar(obterClock(), "ARQ_REMOVER", $"FCB {fcb.IdArquivo}", $"Arquivo '{nomeArquivo}' removido de '{pai.ObterCaminhoAbsoluto()}'.");
        }

        #region Auxiliares de Disco e Caminhos

        private int EncontrarBlocoLivreDisco()
        {
            for (int i = 0; i < TOTAL_BLOCOS_DISCO; i++)
            {
                if (!discoSimulado[i].Ocupado)
                    return i;
            }
            throw new DiskFullException("Espaço em disco esgotado na simulação.");
        }

        private void AtualizarEncadeamentoBlocosDisco(FCB fcb)
        {
            int blocosNecessarios = fcb.QuantidadeBlocos;
            while (fcb.BlocosAlocados.Count < blocosNecessarios)
            {
                int novoBlocoId = EncontrarBlocoLivreDisco();
                discoSimulado[novoBlocoId].Ocupado = true;

                // Aponta o último bloco da cadeia para este novo bloco
                int ultimoBlocoId = fcb.BlocosAlocados[^1];
                discoSimulado[ultimoBlocoId].ProximoBlocoId = novoBlocoId;

                fcb.MapearBlocoEncadeado(novoBlocoId);
            }
        }

        private Diretorio NavegarParaDiretorio(string caminho)
        {
            string[] partes = NormalizarCaminho(caminho);
            Diretorio atual = Raiz;

            foreach (string parte in partes)
            {
                if (!atual.Subdiretorios.TryGetValue(parte, out Diretorio? proximo))
                {
                    throw new DirectoryNotFoundException($"Diretório '{parte}' não encontrado no caminho '{caminho}'.");
                }
                atual = proximo;
            }

            return atual;
        }

        private FCB ObterArquivo(string caminho)
        {
            (Diretorio pai, string nomeArquivo) = ObterDiretorioPaiENome(caminho);

            if (!pai.Arquivos.TryGetValue(nomeArquivo, out FCB? fcb))
            {
                throw new FileNotFoundException($"Arquivo '{nomeArquivo}' não encontrado.");
            }

            return fcb;
        }

        private (Diretorio Pai, string NomeArquivo) ObterDiretorioPaiENome(string caminho)
        {
            string[] partes = NormalizarCaminho(caminho);
            if (partes.Length == 0)
            {
                throw new ArgumentException("Caminho de arquivo inválido.");
            }

            string nomeArquivo = partes[^1];
            string[] partesDiretorio = partes[..^1];

            Diretorio atual = Raiz;
            foreach (string parte in partesDiretorio)
            {
                if (!atual.Subdiretorios.TryGetValue(parte, out Diretorio? proximo))
                {
                    throw new DirectoryNotFoundException($"Diretório intermediário '{parte}' não encontrado.");
                }
                atual = proximo;
            }

            return (atual, nomeArquivo);
        }

        private static string[] NormalizarCaminho(string caminho)
        {
            if (string.IsNullOrWhiteSpace(caminho)) return Array.Empty<string>();
            return caminho.Split('/', StringSplitOptions.RemoveEmptyEntries);
        }

        private static DescritorArquivo ObterDescritor(PCB processo, int fd)
        {
            if (processo.TabelaArquivosAbertos.TryGetValue(fd, out DescritorArquivo? descritor) && descritor != null)
            {
                return descritor;
            }
            throw new InvalidOperationException($"Descritor {fd} inválido para o processo {processo.IdProcesso}.");
        }

        #endregion
    }

    public class DiskFullException : Exception
    {
        public DiskFullException(string message) : base(message) { }
    }
}