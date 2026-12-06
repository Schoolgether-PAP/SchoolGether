# Chat, tarefas e contas no site

Estado em 06/12/2026: implementação Web verificada localmente e revista no ramo `feature/workspace-filters-accounts`. Não foi publicada nem foi aplicada uma migração em produção. A evidência de verificação fica no registo de colaboração da entrega.

## Contas neste navegador

O menu do perfil permite adicionar, trocar e terminar sessões individuais ou todas as sessões guardadas neste navegador. Entrar numa segunda conta conserva a primeira. Os nomes e e-mails locais servem apenas para apresentar a lista: a ativação valida a conta no servidor.

O arquivo IndexedDB separa os refresh tokens pela origem da API e pelo ID da conta. Os access tokens ficam em memória e as palavras-passe não são guardadas. Cada separador pode manter uma conta ativa diferente; ao restaurar a sessão, o arquivo indica a conta escolhida mais recentemente neste navegador. A rotação de credenciais e a saída usam Web Locks por conta; sem esse mecanismo, o site exige nova autenticação para uma conta guardada, em vez de arriscar reutilizar um refresh token em simultâneo.

Uma geração de sessão invalida respostas iniciadas pela conta anterior. Antes da troca, gravações e operações com resultado incerto bloqueiam a mudança; alterações ainda não guardadas exigem confirmação de descarte. Uma saída local sem confirmação de revogação remota é apresentada como tal.

## Conversas privadas

O Chat permite conversas de texto entre dois participantes. Professores da mesma instituição podem conversar entre si; professor e aluno precisam de um vínculo académico comum válido. Administradores não ganham acesso às mensagens privadas pelo seu papel administrativo. Não existem conversas entre instituições.

A pesquisa procura nomes e conteúdo apenas nas conversas autorizadas. A lista de destinatários, as conversas e as mensagens são paginadas no servidor. A conversa visível é atualizada a cada cinco segundos enquanto o separador está visível. O histórico é apresentado como texto, sem executar HTML.

Cada envio conserva uma chave `client_id` para permitir repetir pedidos após falhas sem duplicar mensagens. A recuperação dos pedidos incertos fica em `sessionStorage` por separador, API e conta: sobrevive a recargas e reentrada no mesmo separador, sem outro separador poder substituir ou apagar o pedido. Não é uma recuperação garantida depois de fechar o separador. As escritas são ordenadas por conversa até à confirmação da transação, evitando falhas no cursor do histórico; conversas diferentes podem escrever em simultâneo.

Abrir novamente o mesmo par reutiliza a conversa. A perda de um vínculo impede novas leituras e envios, conservando o histórico no servidor. Neste modelo, um vínculo atual é um vínculo ativo e válido, mesmo que o seu ano letivo seja anterior; não existe ainda uma configuração institucional que determine a expiração automática por calendário.

Os endpoints ficam em `/api/v1/conversations`: listagem e pesquisa, `recipients`, abertura, histórico e envio em `{id}/messages`, e reconciliação de operações com resultado incerto. Os contratos estão no módulo `Conversations` de Contracts e ApiClient.

## Tarefas, entregas e feedback

O professor escolhe ano, turma e disciplina entre os seus contextos autorizados. Pode guardar uma tarefa como rascunho, editar, publicar e arquivar. O aluno vê apenas as tarefas publicadas dos seus próprios contextos. A barra de disciplinas usa os IDs para distinguir disciplinas com nomes iguais e inclui a opção Todas.

A resposta do aluno é um rascunho editável até ser enviada. A entrega enviada fica fixa, com proteção contra repetições e edições concorrentes. É possível entregar depois do prazo, ficando o atraso assinalado. O prazo é guardado em UTC e o formulário identifica o fuso do navegador usado para o apresentar.

O professor autorizado consulta as entregas e escreve feedback individual. Cada aluno consulta apenas a sua resposta e feedback. Arquivar retira a tarefa das listas normais, preserva o histórico e impede alterações. Esta entrega usa apenas texto: classificações numéricas, ficheiros, rubricas e pontos não fazem parte deste percurso.

Os endpoints ficam em `/api/v1/coursework`: listagem por ano/disciplina, criação, edição, publicação, arquivo, rascunho/entrega em `{id}/submission`, consulta docente em `{id}/submissions` e feedback individual. Os contratos ficam no módulo `Coursework` de Contracts e ApiClient.

## Persistência e âmbito

Os dois módulos têm entidades, serviços, stores e controladores próprios. O acesso a vínculos académicos passa pelas interfaces do módulo Academic. As tabelas são isoladas por instituição, com filtros, índices, controlo de escrita e auditoria. As alterações de esquema são feitas por migração EF Core.

O percurso implementado nesta etapa é Web. A API e os clientes HTTP são partilhados com a aplicação móvel; os novos ecrãs nativos MAUI ainda não foram implementados ou executados num dispositivo.

Ver a [especificação aprovada](superpowers/specs/2026-12-04-chat-tasks-multiple-accounts-design.md), o [plano](superpowers/plans/2026-12-06-chat-tasks-accounts.md) e o [registo da entrega](../colaboracao-ia/registos/2026-12-06-chat-tarefas-contas-codex.md).
