using System;
using System.Collections.Generic;
using System.Runtime.Intrinsics.Arm;
using Projeto_SO.Config_GerencMem;
using Projeto_SO.Config_PCB;

namespace Projeto_SO
{
    // Gerencia a memória física (RAM), a tradução de endereços virtuais, o tratamento de Page Faults
    // e a aplicação das políticas de substituição de páginas
    public class GerenciadorMemoria
    {
        public Moldura[] molduras { get; private set; }
        public IPoliticaSubstituicaoPagina politicaSubstituicao { get; private set; }
        public int TamanhoPagina { get; private set; }

        //Tempo de atraso(em clocks) necessário para carregar uma página do disco para a RAM.
        public int TempoAtendimentoFaltaPagina { get; private set; }

        //Construtor
        public GerenciadorMemoria(int totalMolduras, int tamanhoPagina, int tempoAtendimento, IPoliticaSubstituicaoPagina politica)
        {
            if (tamanhoPagina <= 0)
            {
                throw new ArgumentException("O tamanho da página deve ser estritamente maior que zero.", nameof(tamanhoPagina));
            }

            this.TamanhoPagina = tamanhoPagina;
            this.TempoAtendimentoFaltaPagina = tempoAtendimento;
            this.politicaSubstituicao = politica;

            molduras = new Moldura[totalMolduras];
            for (int i = 0; i < totalMolduras; i++)
            {
                molduras[i] = new Moldura(i);
            }
        }

        // Traduz o endereço lógico e verifica se a página associada está presente na RAM (Hit ou Miss).
        //True em caso de Hit (página na RAM); False em caso de Page Fault
        public bool AcessarMemoria(PCB processo, int enderecoLogico, List<PCB> listaProcessos)
        {
            if (TamanhoPagina <= 0)
            {
                throw new InvalidOperationException("O tamanho da página deve ser maior que zero.");
            }

            int numeroPagina = enderecoLogico / TamanhoPagina;

            // Hit: A página já está carregada na RAM
            if (processo.TabelaPaginas.EstaPresente(numeroPagina))
            {
                return true;
            }

            // Page Fault: A página precisa ser trazida para a RAM
            TratarFaltaPagina(processo, numeroPagina, listaProcessos);
            return false;
        }


        public void TratarFaltaPagina(PCB processo, int numeroPagina, List<PCB> listaProcessos)
        {
            int indiceMolduraAlocada = -1;

            // 1° Procura por uma moldura física livre
            for (int i = 0; i < molduras.Length; i++)
            {
                if (molduras[i].EstaLivre)
                {
                    indiceMolduraAlocada = i;
                    break;
                }
            }

            // 2° Se a RAM estiver cheia, seleciona uma vítima via FIFO
            if (indiceMolduraAlocada == -1)
            {
                indiceMolduraAlocada = politicaSubstituicao.SelecionarMolduraVitima(molduras);
                Moldura molduraVitima = molduras[indiceMolduraAlocada];

                // Desmapeia a página do processo dono antigo da moldura
                if (molduraVitima.IdProcessoDono.HasValue && molduraVitima.IdPaginaAlocada.HasValue)
                {
                    int idProcessoAntigo = molduraVitima.IdProcessoDono.Value;
                    int paginaAntiga = molduraVitima.IdPaginaAlocada.Value;

                    if (listaProcessos != null)
                    {
                        PCB? processoAntigo = listaProcessos.Find(p => p.IdProcesso == idProcessoAntigo);
                        processoAntigo?.TabelaPaginas.DesmapearPagina(paginaAntiga);
                    }
                }

                molduraVitima.Liberar();
            }

            // 3° Aloca a moldura física para a nova página e associa na Tabela de Páginas
            molduras[indiceMolduraAlocada].Alocar(numeroPagina, processo.IdProcesso);
            processo.TabelaPaginas.MapearPagina(numeroPagina, indiceMolduraAlocada, presente: true);

            // Registra a moldura na política FIFO apenas se for uma nova moldura
            politicaSubstituicao.RegistrarUsoMoldura(indiceMolduraAlocada);
        }
    }
}