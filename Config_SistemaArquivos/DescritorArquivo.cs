using Projeto_SO.SistemaArquivos;
using System;
using System.Collections.Generic;
using System.Text;

namespace Projeto_SO.SistemaArquivos
{
    // Arquivo aberto por um processo: aponta para o FCB e guarda a posição atual
    public class DescritorArquivo // abertura de arquivo por processo
    {
        public FCB Arquivo { get; private set; } // arquivo real que foi aberto 

        // posição atual de leitura/escrita no arquivo
        public int Posicao { get; set; }

        public DescritorArquivo(FCB arquivo) // construtor: recebe o arquivo que está sendo aberto
        {
            Arquivo = arquivo; // guarda o arquivo real que foi aberto
            Posicao = 0; // posição inicial de leitura/escrita no arquivo
        }
    }
}