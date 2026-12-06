# Chat, tarefas e contas — implementação

O utilizador aprovou em 06/12 a implementação completa da proposta de 04/12. Plano em `docs/superpowers/plans/2026-12-06-chat-tasks-accounts.md`; funcionamento em `docs/chat-coursework-accounts.md`.

## Implementado

- Sessões simultâneas por conta/API em IndexedDB, coordenação de refresh/saída, validação do perfil, menu de contas e guards de rascunhos/gravações/pedidos incertos nos editores existentes.
- Módulo Conversations nas quatro camadas, Contracts/ApiClient e ecrã Chat: pesquisa, destinatários autorizados, histórico, polling e reenvio idempotente. Recibos de abertura ligam cada chave ao seu resultado. Recuperação incerta por separador em sessionStorage; escritas da mesma conversa ordenadas até ao commit.
- Módulo Coursework nas quatro camadas, Contracts/ApiClient e ecrã Tarefas: ano/disciplinas, rascunho/publicação/arquivo, entrega de texto fixa e feedback privado. Autorização académica em lote e paginação SQL antes dos textos.
- Migração `20261206143509_ChatAndCoursework`: cinco tabelas novas, índices e FKs compostas por instituição. SQL revisto, `has-pending-model-changes` sem diferenças e aplicação em MySQL temporário aprovada. Sem migração de produção.
- Âmbito Web; novos ecrãs MAUI não implementados nem executados num dispositivo.

## Revisão e testes

Todos os achados importantes das revisões foram corrigidos e revistos novamente. A revisão global final encontrou dois P3, também corrigidos/revistos: confirmação ao abandonar rascunho do Chat e estado ARIA explícito nos filtros. Sem achados abertos nessa revisão.

Resultados: ApiClient **105/105**; Web **69/69**, incluindo Chat **16** e Coursework **6**; Node VM/helper **7/7**, com `--experimental-vm-modules`; HTTP Chat SQLite **2/2**, HTTP Coursework **3/3**; domínio Chat **2/2**, Coursework **6/6**. Web Release/publish e host local compilaram sem avisos/erros. `git diff --check` aprovado. Suites alargadas ApiClient/Web verificaram também o impacto dos guards nos componentes existentes.

MySQL 8 real e descartável: Coursework **1/1**; Conversations **1/1** combinado, com isolamento, pesquisa, recibos/idempotência, perda de vínculo entre autorização/leitura, duas conversas independentes a escrever e duas escritas na mesma conversa com ID atribuído antes do commit. A corrida de commit teve RED reproduzido e GREEN após o bloqueio da conversa. As instâncias e dados temporários foram removidos pelo runner.

## Navegador

API real de testes/SQLite isolado e contas fictícias: login, adicionar aluno sem sair do professor, trocar sem palavra-passe, restaurar após recarga, contas ativas diferentes em dois separadores e saída individual conservando a outra conta. A lista desatualizada foi primeiro reproduzida e, após correção, confirmou-se imediatamente apenas a conta docente no login.

Percurso de Tarefas: criar/publicar, filtrar disciplina, guardar/enviar resposta, consultar entrega como professor, guardar feedback e voltar à conta do aluno para o ler. Prazo válido rejeitado foi reproduzido: o helper não aceitava os segundos normalizados pelo Blazor. Corrigido com 4 regressões Node, preservando rejeição de datas inválidas/DST, e criação repetida com sucesso. Vista móvel a 390 px sem overflow; computador a 1280 px. Pacote final confirmou `aria-pressed="true"` no filtro selecionado.

Chat: conversa autorizada docente/aluno, envio/resposta, pesquisa por conteúdo, nenhum resultado e reposição da lista. Uma mensagem enviada no separador do aluno apareceu automaticamente no docente, sem recarregar.

## Tentativas falhadas e limites

A suite standalone de navegador não arrancou por falta de Playwright: não conta como aprovada nem foi instalada uma dependência para a executar; os fluxos usaram a ferramenta de navegador disponível. Node VM sem a flag exigida falhou antes dos testes; a execução correta passou. A primeira tentativa MySQL foi interrompida por erro de compilação num teste em alteração, corrigido; outra encontrou uma expectativa de paginação que ignorava a mensagem acrescentada pelo cenário concorrente, corrigida antes da aprovação final. Não foram usados dados/base de produção.

## Decisões de implementação

- Prosseguir sem repetir a aprovação: o utilizador já aprovou o âmbito. Se a interpretação estiver errada, o custo é rever trabalho local reversível.
- Vínculos académicos ativos continuam válidos em anos anteriores: não existe ano corrente institucional no modelo. Expiração por calendário exige decisão/alteração posterior.
- Entrega incerta inacessível permite fecho local só com confirmação explícita, explicando resultado desconhecido e sem repetir com outra chave: há uma resposta imutável por aluno/tarefa. Pode ser necessário recuperar acesso para consultar o resultado no servidor.
- Recuperação do Chat por separador evita colisões entre pedidos incertos; o limite é não garantir recuperação depois de fechar esse separador.

## Entrega

Fonte verificada e revista no commit `707cdc4`, enviado para o ramo `feature/workspace-filters-accounts`. PR [#28](https://github.com/Schoolgether-PAP/SchoolGether/pull/28) aberta para `feature/workspace-header-approved`, sem conflitos detetados no GitHub. As verificações CI ficam associadas à PR; os resultados locais estão documentados acima. Sem integração, migração ou publicação de produção. Demonstração: `http://127.0.0.1:63447/app/?view=area`, dependente dos processos locais em execução. Host, configuração e dados fictícios ficam fora do repositório, em `C:\PAP\artifacts\collaboration-qa-20261206`. As contas locais não são contas de produção.
