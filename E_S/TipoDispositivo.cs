using System;
using System.Collections.Generic;
using System.Text;

namespace Projeto_SO.E_S
{
    public enum TipoDispositivo
    {
        Bloco, // Transferência em blocos (ex: disco). Tempo de serviço fixo por requisição
               // valor 0: dispositivo de bloco
        Caractere  // Transferência de caractere a caractere (ex: teclado, mouse)
                   // Tempo de serviço proporcional ao tamanho da requisição
                   // valor 1: dispositivo de caractere
    }
}