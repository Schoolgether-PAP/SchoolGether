# Listas conforme a referência — 11/12/2026

Pedido: aproximar o site dos designs fornecidos, retirar «Abrir» e permitir clicar em toda a tarefa, com comportamento semelhante noutras áreas apropriadas.

- Componente `WorkspaceRow`: botão nativo com área estendida, foco visível e ações independentes. Tarefas com linhas compactas, metadados e estado; editar/publicar/arquivar passam ao menu de três pontos.
- Cartões de turma mantêm a abertura existente em toda a superfície; retirado o botão duplicado.
- Materiais e planificações passam a revelar conteúdo ao clicar na linha ou usar o teclado. Edição/arquivo continuam separados. Os controlos de ficheiros mantêm-se montados para conservar operações pendentes e não é permitido recolher durante envio.
- Atualizados identificadores de versão das folhas de estilo para evitar apresentar o CSS anterior após recarregar a aplicação.
- 78 testes Web aprovados, incluindo dois testes do componente que distinguem ação secundária, abertura e estado desativado. Release Web compilada localmente. Revisão estática independente encontrou uma sobreposição de menus, corrigida elevando a linha com menu aberto.
- No navegador: clique no espaço vazio da tarefa abriu o detalhe; menu da primeira tarefa sobre a seguinte e Editar verificados; material e planificação abriram com Enter. Conteúdo de demonstração fictício, sem mudanças na base online. A referência visual não foi usada para simular contagens ou operações inexistentes.

Demonstração atualizada no mesmo endereço local http://127.0.0.1:63458/app/?view=area. Sem publicação, commit ou push.

Verificação visual final em claro e escuro, e a 390×844: tarefas e planificação sem overflow horizontal (documento 375 px para viewport 390 px), zero botões aninhados. Menu móvel e leitura da planificação com Enter confirmados. Preferência de tema Automático e tamanho normal do navegador restaurados após os testes. Provas: C:/PAP/artifacts/site-continuation-20261211/tarefas-linhas-clicaveis-claro.png e tarefas-linhas-clicaveis-mobile.png. Um diálogo de descarte do teste de Cancelar bloqueou a automação; o utilizador confirmou o fecho e a verificação foi retomada num separador limpo. O separador antigo foi encerrado.
