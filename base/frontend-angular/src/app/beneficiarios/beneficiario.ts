export interface Beneficiario {
  id: string;
  nome_completo: string;
  cpf: string;
  data_nascimento: string;
  status: 'ATIVO' | 'INATIVO';
  plano_id: string;
  data_cadastro: string;
}

export interface BeneficiarioRequisicao {
  nome_completo: string;
  cpf: string;
  data_nascimento: string;
  plano_id: string;
  status?: 'ATIVO' | 'INATIVO';
}

export interface EnvelopePaginado<T> {
  dados: T[];
  pagina: number;
  tamanho: number;
  total: number;
}