import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, inject, signal, computed } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';

import { mensagemDeErro } from '../nucleo/api';
import { BeneficiarioServico } from './beneficiario-servico';
import { Beneficiario } from './beneficiario';
import { PlanoServico } from '../planos/plano-servico';
import { Plano } from '../planos/plano';
import { BeneficiarioFormulario } from './beneficiario-formulario';

@Component({
    selector: 'app-beneficiarios-lista',
    standalone: true,
    imports: [FormsModule, BeneficiarioFormulario],
    templateUrl: './beneficiarios-lista.html',
    styleUrl: './beneficiarios-lista.css'
})
export class BeneficiariosLista {
    private readonly servico = inject(BeneficiarioServico);
    private readonly planoServico = inject(PlanoServico);
    private readonly destroyRef = inject(DestroyRef);

    protected readonly beneficiarios = signal<Beneficiario[]>([]);
    protected readonly planos = signal<Plano[]>([]);
    protected readonly carregando = signal(true);
    protected readonly erro = signal<string | null>(null);

    protected readonly pagina = signal(1);
    protected readonly tamanho = signal(10);
    protected readonly total = signal(0);

    protected readonly filtroStatus = signal('');
    protected readonly filtroPlano = signal('');

    protected readonly exibindoFormulario = signal(false);
    protected readonly beneficiarioEmEdicao = signal<Beneficiario | null>(null);

    protected readonly planosMap = computed(() => {
        const mapa = new Map<string, string>();
        for (const p of this.planos()) {
            mapa.set(p.id, p.nome);
        }
        return mapa;
    });

    protected readonly temMaisPaginas = computed(() => {
        return (this.pagina() * this.tamanho()) < this.total();
    });

    constructor() {
        this.carregarPlanos();
        this.carregarBeneficiarios();
    }

    private carregarPlanos(): void {
        this.planoServico.listar()
            .pipe(takeUntilDestroyed(this.destroyRef))
            .subscribe({
                next: (planos: Plano[]) => this.planos.set(planos),
                error: () => this.erro.set('Não foi possível carregar os planos para o filtro.')
            });
    }

    protected carregarBeneficiarios(): void {
        this.carregando.set(true);
        this.erro.set(null);

        const status = this.filtroStatus() || undefined;
        const plano = this.filtroPlano() || undefined;

        this.servico.listar(this.pagina(), this.tamanho(), status, plano)
            .pipe(takeUntilDestroyed(this.destroyRef))
            .subscribe({
                next: (envelope: { dados: Beneficiario[]; total: number }) => {
                    this.beneficiarios.set(envelope.dados);
                    this.total.set(envelope.total);
                    this.carregando.set(false);
                },
                error: (resposta: HttpErrorResponse) => {
                    this.erro.set(mensagemDeErro(resposta));
                    this.carregando.set(false);
                }
            });
    }

    protected aplicarFiltros(): void {
        this.pagina.set(1);
        this.carregarBeneficiarios();
    }

    protected mudarPagina(delta: number): void {
        const novaPagina = this.pagina() + delta;
        if (novaPagina > 0) {
            this.pagina.set(novaPagina);
            this.carregarBeneficiarios();
        }
    }

    protected excluir(id: string): void {
        if (!confirm('Deseja realmente excluir este beneficiário?')) {
            return;
        }

        this.erro.set(null);
        this.servico.excluir(id)
            .pipe(takeUntilDestroyed(this.destroyRef))
            .subscribe({
                next: () => this.carregarBeneficiarios(),
                error: (resposta: HttpErrorResponse) => this.erro.set(mensagemDeErro(resposta))
            });
    }

    protected abrirNovo(): void {
        this.beneficiarioEmEdicao.set(null);
        this.exibindoFormulario.set(true);
    }

    protected abrirEdicao(beneficiario: Beneficiario): void {
        this.beneficiarioEmEdicao.set(beneficiario);
        this.exibindoFormulario.set(true);
    }

    protected fecharFormulario(recarregar: boolean = false): void {
        this.exibindoFormulario.set(false);
        this.beneficiarioEmEdicao.set(null);
        if (recarregar) this.carregarBeneficiarios();
    }
}