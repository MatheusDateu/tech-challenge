using Desafio.Api.Dominio;
using Desafio.Api.Infraestrutura;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Desafio.Api.Aplicacao;

public class BeneficiarioServico(AppDbContext db)
{
    private const string CodigoViolacaoDeUnicidade = "23505";
    private const string CodigoViolacaoChaveEstrangeira = "23503";

    public async Task<(IReadOnlyList<Beneficiario> Dados, int Total)> ListarAsync(
        int pagina,
        int tamanho,
        StatusBeneficiario? status,
        Guid? planoId,
        CancellationToken cancellationToken)
    {
        var query = db.Beneficiarios.AsNoTracking();

        if (status.HasValue)
        {
            query = query.Where(b => b.Status == status.Value);
        }

        if (planoId.HasValue)
        {
            query = query.Where(b => b.PlanoId == planoId.Value);
        }

        var total = await query.CountAsync(cancellationToken);

        var dados = await query
            .OrderBy(b => b.NomeCompleto)
            .Skip((pagina - 1) * tamanho)
            .Take(tamanho)
            .ToListAsync(cancellationToken);

        return (dados, total);
    }

    public async Task<Beneficiario> ObterAsync(Guid id, CancellationToken cancellationToken)
    {
        return await db.Beneficiarios.FirstOrDefaultAsync(b => b.Id == id, cancellationToken)
               ?? throw new NaoEncontradoException("Beneficiário não encontrado");
    }

    public async Task<Beneficiario> CriarAsync(BeneficiarioCriacaoDados dados, CancellationToken cancellationToken)
    {
        await GarantirPlanoValidoAsync(dados.PlanoId, cancellationToken);

        var beneficiario = new Beneficiario(
            dados.NomeCompleto,
            dados.Cpf,
            dados.DataNascimento,
            dados.PlanoId);

        db.Beneficiarios.Add(beneficiario);
        await SalvarAsync(cancellationToken);

        return beneficiario;
    }

    public async Task<Beneficiario> AtualizarAsync(Guid id, BeneficiarioAtualizacaoDados dados, CancellationToken cancellationToken)
    {
        var beneficiario = await ObterAsync(id, cancellationToken);

        if (beneficiario.PlanoId != dados.PlanoId)
        {
            await GarantirPlanoValidoAsync(dados.PlanoId, cancellationToken);
        }

        beneficiario.AtualizarDados(
            dados.NomeCompleto,
            dados.DataNascimento,
            dados.PlanoId,
            dados.Status);

        await SalvarAsync(cancellationToken);

        return beneficiario;
    }

    public async Task ExcluirAsync(Guid id, CancellationToken cancellationToken)
    {
        var beneficiario = await ObterAsync(id, cancellationToken);

        beneficiario.Excluir();
        await SalvarAsync(cancellationToken);
    }

    private async Task GarantirPlanoValidoAsync(Guid planoId, CancellationToken cancellationToken)
    {
        // O Query Filter do DbContext cuida de ocultar os planos excluídos logicamente automaticamente
        var planoExiste = await db.Planos.AnyAsync(p => p.Id == planoId, cancellationToken);

        if (!planoExiste)
        {
            throw new NaoProcessavelException("O plano informado não existe");
        }
    }

    private async Task SalvarAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException excecao) when (excecao.InnerException is PostgresException postgres)
        {
            if (postgres.SqlState == CodigoViolacaoDeUnicidade)
            {
                throw new ConflitoException("Já existe beneficiário cadastrado com esse CPF");
            }

            if (postgres.SqlState == CodigoViolacaoChaveEstrangeira)
            {
                throw new NaoProcessavelException("O plano informado não existe");
            }

            throw;
        }
    }
}

public sealed record BeneficiarioCriacaoDados(
    string? NomeCompleto,
    string? Cpf,
    DateOnly DataNascimento,
    Guid PlanoId);

public sealed record BeneficiarioAtualizacaoDados(
    string? NomeCompleto,
    DateOnly DataNascimento,
    Guid PlanoId,
    StatusBeneficiario Status);