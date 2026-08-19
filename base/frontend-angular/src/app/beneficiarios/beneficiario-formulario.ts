import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, EventEmitter, Input, OnInit, Output, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';

import { mensagemDeErro } from '../nucleo/api';
import { BeneficiarioServico } from './beneficiario-servico';
import { Beneficiario, BeneficiarioRequisicao } from './beneficiario';
import { Plano } from '../planos/plano';

function validarCpf(control: AbstractControl): ValidationErrors | null {
  const cpf = control.value;
  if (!cpf) return null;
  
  if (!/^\d{11}$/.test(cpf) || /^(\d)\1{10}$/.test(cpf)) {
    return { cpfInvalido: true };
  }

  let soma = 0;
  for (let i = 0; i < 9; i++) soma += parseInt(cpf.charAt(i)) * (10 - i);
  let resto = 11 - (soma % 11);
  if (resto === 10 || resto === 11) resto = 0;
  if (resto !== parseInt(cpf.charAt(9))) return { cpfInvalido: true };

  soma = 0;
  for (let i = 0; i < 10; i++) soma += parseInt(cpf.charAt(i)) * (11 - i);
  resto = 11 - (soma % 11);
  if (resto === 10 || resto === 11) resto = 0;
  if (resto !== parseInt(cpf.charAt(10))) return { cpfInvalido: true };

  return null;
}

function validarDataPassada(control: AbstractControl): ValidationErrors | null {
  if (!control.value) return null;
  const dataInformada = new Date(control.value);
  const hoje = new Date();
  hoje.setHours(0, 0, 0, 0);
  
  if (dataInformada >= hoje) {
    return { dataFutura: true };
  }
  return null;
}

@Component({
  selector: 'app-beneficiario-formulario',
  standalone: true,
  imports: [ReactiveFormsModule],
  templateUrl: './beneficiario-formulario.html',
  styleUrl: './beneficiario-formulario.css'
})
export class BeneficiarioFormulario implements OnInit {
  private readonly servico = inject(BeneficiarioServico);
  private readonly destroyRef = inject(DestroyRef);

  @Input({ required: true }) planos!: Plano[];
  @Input() beneficiarioEdicao: Beneficiario | null = null;

  @Output() salvo = new EventEmitter<void>();
  @Output() cancelado = new EventEmitter<void>();

  protected readonly enviando = signal(false);
  protected readonly erro = signal<string | null>(null);

  protected readonly form = new FormGroup({
    nome_completo: new FormControl('', [Validators.required, Validators.minLength(3), Validators.maxLength(120)]),
    cpf: new FormControl('', [Validators.required, validarCpf]),
    data_nascimento: new FormControl('', [Validators.required, validarDataPassada]),
    plano_id: new FormControl('', [Validators.required]),
    status: new FormControl<'ATIVO' | 'INATIVO'>('ATIVO')
  });

  ngOnInit(): void {
    if (this.beneficiarioEdicao) {
      this.form.patchValue(this.beneficiarioEdicao);
      this.form.controls.cpf.disable(); // CPF não é editável na edição
    }
  }

  protected salvar(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.enviando.set(true);
    this.erro.set(null);

    const dados = this.form.getRawValue() as BeneficiarioRequisicao;
    
    const requisicao$ = this.beneficiarioEdicao 
      ? this.servico.atualizar(this.beneficiarioEdicao.id, dados)
      : this.servico.criar(dados);

    requisicao$
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => this.salvo.emit(),
        error: (resposta: HttpErrorResponse) => {
          this.erro.set(mensagemDeErro(resposta));
          this.enviando.set(false);
        }
      });
  }
}