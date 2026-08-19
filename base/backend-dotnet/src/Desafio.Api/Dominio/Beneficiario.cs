using System.Text.RegularExpressions;

namespace Desafio.Api.Dominio;

public enum StatusBeneficiario
{
    ATIVO,
    INATIVO
}

public partial class Beneficiario
{
    private Beneficiario()
    {
    }

    public Beneficiario(string? nomeCompleto, string? cpf, DateOnly dataNascimento, Guid planoId)
        : this(Guid.NewGuid(), nomeCompleto, cpf, dataNascimento, planoId)
    {
    }

    public Beneficiario(Guid id, string? nomeCompleto, string? cpf, DateOnly dataNascimento, Guid planoId)
    {
        Id = id;
        Status = StatusBeneficiario.ATIVO;
        DataCadastro = DateTime.UtcNow;

        cpf = cpf?.Trim() ?? string.Empty;
        var detalhes = new List<DetalheErro>();

        if (cpf.Length == 0)
        {
            detalhes.Add(new DetalheErro("cpf", "obrigatorio"));
        }
        else if (!GetFormatoDoCpf().IsMatch(cpf) || !CpfEhValido(cpf))
        {
            detalhes.Add(new DetalheErro("cpf", "formato_invalido"));
        }

        if (detalhes.Count > 0)
        {
            throw new ValidacaoException("Dados do beneficiário inválidos", detalhes);
        }

        Cpf = cpf;
        AtualizarDados(nomeCompleto, dataNascimento, planoId, StatusBeneficiario.ATIVO);
    }

    public Guid Id { get; private set; }
    public string NomeCompleto { get; private set; } = null!;
    public string Cpf { get; private set; } = null!;
    public DateOnly DataNascimento { get; private set; }
    public StatusBeneficiario Status { get; private set; }
    public Guid PlanoId { get; private set; }
    public Plano? Plano { get; private set; }
    public DateTime DataCadastro { get; private set; }
    public DateTime? ExcluidoEm { get; private set; }

    public void AtualizarDados(string? nomeCompleto, DateOnly dataNascimento, Guid planoId, StatusBeneficiario status)
    {
        nomeCompleto = nomeCompleto?.Trim() ?? string.Empty;

        var dadosCadastraisAlterados =
            NomeCompleto != nomeCompleto ||
            DataNascimento != dataNascimento ||
            PlanoId != planoId;

        if (Status == StatusBeneficiario.INATIVO && dadosCadastraisAlterados)
        {
            throw new ConflitoException("Beneficiário inativo não pode ter dados cadastrais alterados");
        }

        var detalhes = new List<DetalheErro>();

        if (nomeCompleto.Length == 0)
        {
            detalhes.Add(new DetalheErro("nome_completo", "obrigatorio"));
        }
        else if (nomeCompleto.Length is < 3 or > 120)
        {
            detalhes.Add(new DetalheErro("nome_completo", "tamanho_invalido"));
        }

        if (dataNascimento >= DateOnly.FromDateTime(DateTime.UtcNow))
        {
            detalhes.Add(new DetalheErro("data_nascimento", "data_futura"));
        }

        if (planoId == Guid.Empty)
        {
            detalhes.Add(new DetalheErro("plano_id", "obrigatorio"));
        }

        if (detalhes.Count > 0)
        {
            throw new ValidacaoException("Dados do beneficiário inválidos", detalhes);
        }

        NomeCompleto = nomeCompleto;
        DataNascimento = dataNascimento;
        PlanoId = planoId;
        Status = status;
    }

    public void Excluir() => ExcluidoEm = DateTime.UtcNow;

    private static bool CpfEhValido(string cpf)
    {
        if (cpf.Distinct().Count() == 1)
        {
            return false;
        }

        var multiplicador1 = new int[9] { 10, 9, 8, 7, 6, 5, 4, 3, 2 };
        var multiplicador2 = new int[10] { 11, 10, 9, 8, 7, 6, 5, 4, 3, 2 };

        var tempCpf = cpf[..9];
        var soma = 0;

        for (var i = 0; i < 9; i++)
        {
            soma += (tempCpf[i] - '0') * multiplicador1[i];
        }

        var resto = (soma * 10) % 11;
        if (resto == 10)
        {
            resto = 0;
        }

        var digito = resto.ToString();
        tempCpf += digito;
        soma = 0;

        for (var i = 0; i < 10; i++)
        {
            soma += (tempCpf[i] - '0') * multiplicador2[i];
        }

        resto = (soma * 10) % 11;
        if (resto == 10)
        {
            resto = 0;
        }

        digito += resto.ToString();

        return cpf.EndsWith(digito);
    }

    private static Regex GetFormatoDoCpf()
    {
        return new Regex("^[0-9]{11}$");
    }
}