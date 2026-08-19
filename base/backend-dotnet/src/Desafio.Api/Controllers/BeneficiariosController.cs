using Desafio.Api.Api.Contratos;
using Desafio.Api.Aplicacao;
using Desafio.Api.Dominio;
using Microsoft.AspNetCore.Mvc;

namespace Desafio.Api.Controllers;

[ApiController]
[Route("beneficiarios")]
[Produces("application/json")]
public class BeneficiariosController(BeneficiarioServico servico) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<EnvelopePaginado<BeneficiarioResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Listar(
        [FromQuery] int pagina = 1,
        [FromQuery] int tamanho = 20,
        [FromQuery] StatusBeneficiario? status = null,
        [FromQuery] Guid? plano_id = null,
        CancellationToken cancellationToken = default)
    {
        if (pagina < 1 || tamanho < 1 || tamanho > 100)
        {
            return BadRequest(new ErroResponse("ValidacaoInvalida", "Parâmetros de paginação inválidos", []));
        }

        var (dados, total) = await servico.ListarAsync(pagina, tamanho, status, plano_id, cancellationToken);

        var envelope = new EnvelopePaginado<BeneficiarioResponse>(
            dados.Select(BeneficiarioResponse.De).ToList(),
            pagina,
            tamanho,
            total);

        return Ok(envelope);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<BeneficiarioResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Obter(Guid id, CancellationToken cancellationToken)
    {
        var beneficiario = await servico.ObterAsync(id, cancellationToken);

        return Ok(BeneficiarioResponse.De(beneficiario));
    }

    [HttpPost]
    [ProducesResponseType<BeneficiarioResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Criar([FromBody] BeneficiarioRequest requisicao, CancellationToken cancellationToken)
    {
        var dados = new BeneficiarioCriacaoDados(
            requisicao.NomeCompleto,
            requisicao.Cpf,
            requisicao.DataNascimento,
            requisicao.PlanoId);

        var beneficiario = await servico.CriarAsync(dados, cancellationToken);

        return CreatedAtAction(nameof(Obter), new { id = beneficiario.Id }, BeneficiarioResponse.De(beneficiario));
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<BeneficiarioResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Atualizar(
        Guid id,
        [FromBody] BeneficiarioRequest requisicao,
        CancellationToken cancellationToken)
    {
        if (!requisicao.Status.HasValue)
        {
            return BadRequest(new ErroResponse("ValidacaoInvalida", "Status é obrigatório", []));
        }

        var dados = new BeneficiarioAtualizacaoDados(
            requisicao.NomeCompleto,
            requisicao.DataNascimento,
            requisicao.PlanoId,
            requisicao.Status.Value);

        var beneficiario = await servico.AtualizarAsync(id, dados, cancellationToken);

        return Ok(BeneficiarioResponse.De(beneficiario));
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Excluir(Guid id, CancellationToken cancellationToken)
    {
        await servico.ExcluirAsync(id, cancellationToken);

        return NoContent();
    }
}