# Anos letivos, contas, Chat e Tarefas — 04/12/2026

## Pedido
Troca rápida entre contas adicionadas ao computador, seletores de ano em Turmas e Materiais, pesquisa de conversas existentes e filtro de tarefas por disciplina.

## Implementado e verificado
- AcademicYearSelect reutilizado em Turmas, Materiais e Planificações (consistência do percurso).
- Lista com o ano atual (mudança em setembro), dez anteriores e o seguinte. Qualquer ano selecionado válido fora desta janela é conservado para contextos antigos e rascunhos pendentes. As opções são filtros e não indicam existência de registos.
- Mantém consulta explícita, bloqueios durante pedidos/edição e validações/autorização existentes. Não modifica dados nem API.
- Teste inicial falhou pela ausência do helper; implementação concluída; 27 testes Web aprovados, zero falhas. Revisão independente sem achados acionáveis.
- Navegador com API local controlada: Turmas selecionou e consultou 2024/2025; Materiais selecionou e consultou 2025/2026.
- Evidência local em C:/PAP/artifacts/year-filters-20261204/. Servidor de teste na porta 63444. Alterações de ambiente/contas fictícias não pertencem ao código nem ao pacote público.

## A esclarecer antes de implementar o restante
- Chat/Tarefas ainda usam WorkspaceUnavailable e não têm conversas/tarefas persistidas nesta versão. Perguntado ao utilizador se pretende implementar agora as funcionalidades completas ou demonstrar primeiro os controlos. Não criar listas fictícias para aparentar dados reais.
- Perguntado se a troca de conta deve guardar só identificadores e pedir palavra-passe ou manter várias sessões abertas. Não guardar novas credenciais/tokens antes de definir este comportamento.
- As duas perguntas foram apresentadas de forma assíncrona; ainda sem resposta neste ponto.

## Estado
Código dos anos pronto para partilha; restante pedido em aberto. Não publicar parcialmente a aplicação antes de resolver o âmbito restante. Preservar os registos de publicação anteriores.
