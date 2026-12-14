# Conversas — adaptação da referência

Pedido: aplicar o design da imagem fornecida às conversas existentes.

Implementado no cliente Blazor: vista dividida, lista de destinatários com iniciais e seleção, pesquisa funcional, nova conversa, cabeçalho privado, balões próprios/recebidos, separadores por data, autor/hora, editor inferior e contador. Em largura até 700px alterna lista/histórico; temas usam tokens existentes. Mantidos protocolo de recuperação, paginação, polling, guardas de conta e rascunhos. Sem alteração de API, base de dados ou dependências. Nenhum dado ilustrativo de presença/leitura/grupos/anexos foi copiado.

Validação: 34 testes focados de ChatWorkspaceTests/ExistingEditorAccountGuardTests aprovados, zero falhas. Build/publish Release verificado no artefacto. Validação visual pendente pelo bloqueio anterior da ferramenta de navegador; não foi tentada uma via alternativa para o contornar. Sem publicação online.

Artefactos: C:/PAP/artifacts/chat-design-20261213; logs em C:/PAP/chat-design-tests.log e C:/PAP/chat-design-publish.log.

## Ajuste solicitado: pesquisa única

Removidos os botões Nova conversa e o formulário secundário. A pesquisa principal consulta conversas e pessoas autorizadas; clicar numa pessoa usa a abertura privada existente. Limpar a pesquisa invalida respostas antigas de destinatários. Uma abertura pendente continua recuperável e bloqueia nova pesquisa até ser resolvida. Mantidos rascunhos. Testes focados: 36 aprovados, zero falhas, incluindo pesquisa única e resultados tardios após limpeza. Evidência em C:/PAP/chat-search-tests.log; demonstração estática atualizada no mesmo endereço local, sem reiniciar a API nem apagar dados. Sem inspeção visual automatizada devido ao bloqueio anteriormente registado.
