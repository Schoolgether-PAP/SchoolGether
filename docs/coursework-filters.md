# Pesquisa e filtros de tarefas

A listagem de tarefas aceita pesquisa por título e estados reais, combinados com ano letivo, turma e disciplina. A API filtra antes da contagem/paginação SQL; uma pesquisa não se limita à página carregada. Mantém permissões de instituição e contextos académicos autorizados.

Professor: Todos, Publicadas, Rascunhos. Aluno: Todos, Por entregar, Em atraso, Entregues. Por entregar inclui tarefas vencidas ainda não entregues; Em atraso restringe esse conjunto a prazo anterior ao instante UTC fornecido por TimeProvider. Guardar resposta/anexo em rascunho não é entregar. Só as entregas do aluno autenticado participam nos filtros. Arquivadas continuam excluídas.

GET /api/v1/coursework mantém parâmetros anteriores e acrescenta search (título literal, máximo 200 caracteres após Trim) e status (all/published/draft para professor; all/pending/overdue/submitted para aluno). Valores inválidos ou de outro papel devolvem 400. O cliente codifica os parâmetros. Não há migração/dependência nova.

Na Web, Aplicar filtros recomeça na página 1; alterar título/estado/ano e clicar em paginação também recomeça na primeira página. Disciplina/turma continuam combinadas com os novos filtros. Voltar do detalhe atualiza a lista para refletir novas entregas e avaliações. Os rascunhos/ficheiros e trocas de conta conservam as proteções existentes. Listas não apresentam estados de entrega inventados por linha: os resultados são filtrados no servidor.

Validação: 36 testes focados Web, 5 de cliente HTTP; cenário integrado de filtros e isolamento aprovado em SQLite e execução real MySQL 8 (1 executado, zero ignorados). Revisão independente corrigida e confirmada. Build/publish Release aprovado. Demonstração nova em http://127.0.0.1:63472/app/?view=area, API 63470; a anterior 63468 continua separada com os dados preservados. Sem publicação online. Inspeção visual pendente pelo bloqueio CUA previamente registado.

Artefactos e logs: C:/PAP/artifacts/coursework-filters-20261213. Próximo avanço: percurso de correção de entregas com lista de alunos e navegação entre respostas.
