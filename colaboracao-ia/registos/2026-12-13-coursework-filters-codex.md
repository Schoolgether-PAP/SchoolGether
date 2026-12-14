# Pesquisa e filtros de tarefas

Pedido: continuar com a pesquisa por título e filtros de estado propostos na conversa. Implementada pesquisa literal até 200 caracteres e estados por papel no servidor antes da contagem/paginação. Combina ano/turma/disciplina e impede consultar entregas de outro aluno/instituição. Guardar rascunho não conta como entrega; vencidas não entregues permanecem Por entregar e aparecem em Em atraso.

Web com pesquisa, seletor de estado, Aplicar filtros, vazio/carregamento e reinício de paginação se critérios mudam. Ao voltar do detalhe, recarrega lista. Sem migrações/dependências. ApiClient mantém chamadas posicionais anteriores.

36 testes Web, 5 cliente e execução real do cenário MySQL 8 aprovados. Revisão independente identificou e confirmou correção de paginação com filtro editado. Build/publish Release aprovado. Detalhes em docs/coursework-filters.md e artefactos C:/PAP/artifacts/coursework-filters-20261213. Sem validação visual pelo bloqueio anterior do navegador. Sem publicação online.

Demonstração separada: http://127.0.0.1:63472/app/?view=area; API 63470. Processos locais iniciados: API 24896, Web 9460. Preservada demonstração anterior 63468 e respetiva API/dados. Credenciais fictícias de demonstração inalteradas.
