import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { API_BASE } from '../nucleo/api';
import { Beneficiario, BeneficiarioRequisicao, EnvelopePaginado } from './beneficiario';

@Injectable({ providedIn: 'root' })
export class BeneficiarioServico {
  private readonly http = inject(HttpClient);
  private readonly base = inject(API_BASE);

  listar(
    pagina: number = 1,
    tamanho: number = 20,
    status?: string,
    planoId?: string
  ): Observable<EnvelopePaginado<Beneficiario>> {
    let params = new HttpParams()
      .set('pagina', pagina)
      .set('tamanho', tamanho);

    if (status) {
      params = params.set('status', status);
    }

    if (planoId) {
      params = params.set('plano_id', planoId);
    }

    return this.http.get<EnvelopePaginado<Beneficiario>>(`${this.base}/beneficiarios`, { params });
  }

  obter(id: string): Observable<Beneficiario> {
    return this.http.get<Beneficiario>(`${this.base}/beneficiarios/${id}`);
  }

  criar(dados: BeneficiarioRequisicao): Observable<Beneficiario> {
    return this.http.post<Beneficiario>(`${this.base}/beneficiarios`, dados);
  }

  atualizar(id: string, dados: BeneficiarioRequisicao): Observable<Beneficiario> {
    return this.http.put<Beneficiario>(`${this.base}/beneficiarios/${id}`, dados);
  }

  excluir(id: string): Observable<void> {
    return this.http.delete<void>(`${this.base}/beneficiarios/${id}`);
  }
}