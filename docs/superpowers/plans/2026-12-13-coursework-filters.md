# Pesquisa e estados das tarefas

Pedido autorizado: continuar com pesquisa por título e filtros para professor/aluno. Sem alterar regras de escrita, anexos ou avaliação.

1. Testar HTTP: título literal (máximo 200 caracteres), combinação com turma/disciplina/ano, paginação SQL e estados. Professor all/published/draft; aluno all/pending/overdue/submitted. Pending inclui todas as tarefas não entregues, mesmo vencidas; overdue é o subconjunto com DueAtUtc < agora UTC. Uma resposta em rascunho não conta como entregue. Rejeitar estado desconhecido ou de outro papel (400). Preservar isolamento institucional.
2. Estender ListAsync da aplicação/store com pesquisa/estado e instante TimeProvider; aplicar Where antes de Count/Skip/Take. Manter compatibilidade dos chamadores e sem migração/dependências.
3. Estender query/controller/ApiClient e testar codificação. Web: formulário de pesquisa/estado, reaplicar desde página 1, manter filtros em paginação/disciplina; ano novo limpa disciplina. Não apresentar estado de entrega por linha sem dados fornecidos. Guardas existentes impedem perder operações pendentes.
4. Executar testes focados HTTP/cliente/Web e build Release; revisão independente da alteração; atualizar demonstração local e documentação. Verificação visual pendente pelo bloqueio CUA já registado. Não publicar online.
