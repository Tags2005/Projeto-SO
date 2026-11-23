namespace Projeto_SO.SistemaArquivos
{
    public class FCB
    {
        public int IdArquivo { get; private set; }
        public string Nome { get; private set; }
        public bool PermissaoLeitura { get; set; } = true;
        public bool PermissaoEscrita { get; set; } = true;

        private readonly List<byte> dados = new List<byte>();

        public const int TAMANHO_BLOCO = 64;

        // Estrutura de Alocação Encadeada
        public int PrimeirolBlocoId { get; set; } = -1; // Cabeça da lista encadeada no disco
        public List<int> BlocosAlocados { get; private set; } = new List<int>();

        public int Tamanho => dados.Count;
        public int QuantidadeBlocos => (int)Math.Ceiling((double)Tamanho / TAMANHO_BLOCO);

        public int InstanteCriacao { get; private set; }
        public int InstanteUltimoAcesso { get; private set; }
        public int ContadorAberturas { get; private set; }

        public bool EstaAberto => ContadorAberturas > 0;

        public FCB(int idArquivo, string nome, int instanteCriacao, bool permissaoLeitura = true, bool permissaoEscrita = true)
        {
            IdArquivo = idArquivo;
            Nome = nome;
            InstanteCriacao = instanteCriacao;
            InstanteUltimoAcesso = instanteCriacao;
            PermissaoLeitura = permissaoLeitura;
            PermissaoEscrita = permissaoEscrita;
        }

        public void RegistrarAbertura(int clock)
        {
            ContadorAberturas++;
            InstanteUltimoAcesso = clock;
        }

        public void RegistrarFechamento()
        {
            if (ContadorAberturas > 0)
            {
                ContadorAberturas--;
            }
        }

        public byte[] Ler(int posicao, int quantidade, int clock)
        {
            if (!PermissaoLeitura)
                throw new UnauthorizedAccessException($"Permissão negada: leitura não permitida no arquivo '{Nome}'.");

            int disponiveis = Tamanho - posicao;
            int total = Math.Max(0, Math.Min(quantidade, disponiveis));

            InstanteUltimoAcesso = clock;
            return total == 0 ? Array.Empty<byte>() : dados.GetRange(posicao, total).ToArray();
        }

        public int Escrever(int posicao, byte[] bytes, int clock)
        {
            if (!PermissaoEscrita)
                throw new UnauthorizedAccessException($"Permissão negada: escrita não permitida no arquivo '{Nome}'.");

            foreach (byte b in bytes)
            {
                if (posicao < dados.Count)
                {
                    dados[posicao] = b;
                }
                else
                {
                    dados.Add(b);
                }
                posicao++;
            }

            InstanteUltimoAcesso = clock;
            return bytes.Length;
        }

        public void MapearBlocoEncadeado(int idBloco)
        {
            if (PrimeirolBlocoId == -1)
            {
                PrimeirolBlocoId = idBloco;
            }
            if (!BlocosAlocados.Contains(idBloco))
            {
                BlocosAlocados.Add(idBloco);
            }
        }
    }
}