namespace Desafio.Api.Api.Contratos
{
    public sealed record EnvelopePaginado<T>(
        IReadOnlyList<T> Dados,
        int Pagina,
        int Tamanho,
        int Total
    );
}
