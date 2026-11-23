using Projeto_SO.Config_PCB;

public interface IPoliticaSubstituicaoPagina
{
    int SelecionarMolduraVitima(Moldura[] molduras);
    void RegistrarUsoMoldura(int indiceMoldura);
    void RemoverMoldura(int indiceMoldura);
}