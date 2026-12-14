# Pesquisa unificada e navegação de conversas

Requisitos do utilizador: barra única com sugestões enquanto escreve por título/disciplina/turma, correspondências destacadas, sugestões de filtros com contagens reais, setas/Enter/Esc. Filtros ano/turma/disciplina/estado/prazo em botões/menu, etiquetas removíveis e Limpar tudo. Vazio explica pesquisa e oferece limpar filtros, todos os anos e criar com título pesquisado quando autorizado. Aplicar padrão às listagens existentes, mantendo campos pertinentes por módulo. Chat sem Anterior/Seguinte: carregar mais conversas ao deslocar.

1. Backend: expandir pesquisa de tarefas para título OU contexto autorizado, filtros de prazo/turma e todos os anos reais, metadados de contextos/facetas/contagens. Adaptar pesquisa de materiais/planificações para nomes de contexto e todos os anos, preservando autorizações e paginação SQL. Sem filtrar só a página atual. Tests HTTP/MySQL/cliente e compatibilidade de chamadas anteriores.
2. Componente partilhado WorkspaceSearch (debounce cancelável, sugestões, destaque seguro, teclado), WorkspaceFilter (menu), chips/vazio. Root integra tarefas; aplicar componente a restantes listagens usando pesquisas reais existentes. Filtros só quando suportados pelo módulo.
3. Chat: acumular páginas autorizadas sem repetir registos, sentinel IntersectionObserver com recuperação de erro, cancelamento e limites de pedidos; manter draft/seleção. Testar pesquisa enquanto página antiga chega e carregamentos em duplicado.
4. Screenshots de Nova tarefa: preservar implementação anterior. Funcionalidades adicionais dessa imagem (autosave, agendamento e rubricas) registadas para execução após a pesquisa especificada pelo utilizador, sem simular controlos ou alterar limite de 10 MB aprovado.
5. Revisões independentes por tarefa e final, testes focados/Release, demonstração local. Inspeção visual pendente pelo bloqueio CUA registado, não contornar. Sem publicação online.

Ruling: «todos os ecrãs» aplica-se às listagens/pickers com pesquisa, não a inventar pesquisas em formulários/detalhes ou página institucional. Todos os anos deve abranger anos com contextos autorizados e nunca apenas a lista de opções visual de 12 anos.

Entrega de pesquisa concluída:167Web/8HTTP/1cliente/2JS e MySQL Unified1+Activity1 sem skips, revisões confirmadas, API/Web Release e demo63476/API63474. Detalhes e limitações: docs/unified-search.md. Etapa4 (opções adicionais do editor) continua pendente; visual bloqueado.
