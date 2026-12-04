# Painéis com topo integrado — 04/12/2026

## Pedido aprovado
Pré-visualização docente em http://127.0.0.1:63442/ aprovada. O utilizador pediu retirar o botão inferior de recolher, manter os nomes das áreas, enviar para GitHub e aplicar o mesmo visual aos restantes ecrãs, adaptando às funções de cada perfil.

## Implementação
- WorkspaceAccountMenu comum: perfil no cabeçalho, nome e papel da conta real, menu de perfil/saída e três pontos com opções Automático/Claro/Escuro e ligação ao site.
- AppearanceControls ganha apresentação expandida em opções de rádio; continua a usar saguiPreferences e o armazenamento existente. Outros locais preservam a apresentação anterior.
- MemberWorkspace (professor/aluno), InstitutionPanel e PlatformPanel usam o mesmo componente. Topo na cor do conteúdo, sem faixa roxa ou sino duplicado. Perfil/saída deixam o rodapé lateral. Os menus mantêm rótulos e as áreas autorizadas de cada papel.
- workspace-chrome.css adapta o enquadramento comum e responsivo; conteúdos, tabelas, formulários, guardas de navegação, permissões e callbacks reais continuam nos componentes de cada área.
- A preferência antiga de menu recolhido é ignorada visualmente nos painéis para conservar nomes, contexto institucional e favoritos/recentes. Nenhum botão de recolher é apresentado.
- Recursos de texto e ícones partilhados; sem nomes de teste fixos na aplicação, sem alterações de API/base de dados.

## Verificação
- Web Release aprovado sem avisos/erros. Testes Web: 20 aprovados, incluindo três novos testes de exclusividade dos menus, acesso ao perfil e proteção Busy/saída pelo callback da sessão.
- Aplicação Blazor publicada localmente com API controlada isolada e contas fictícias para os quatro papéis. Não foram utilizadas credenciais/dados de produção.
- Navegador: docente, aluno, administrador institucional e global; topo integrado, ausência do botão de recolher e do sino no cabeçalho, perfil e saída; tema claro/escuro, fecho com Escape e menus móveis a 390px. Desktop a 1242px.
- Administração institucional: visão geral e formulário de configuração consultados, sem submissões. Administração global: pesquisa/navegação e drawer móvel preservados.
- Cenário com data-sidebar=collapsed confirmou favoritos/contexto visíveis, rótulos com clip:none, rail global de 176px e ausência de overflow horizontal.
- Revisão independente identificou ocultação herdada dos favoritos com a preferência recolhida. Corrigida, confirmada no navegador e revista novamente sem achados pendentes.
- Evidência local e servidor QA: C:/PAP/artifacts/app-header-approved-20261204/. Os ajustes de ambiente/contas fictícias existem apenas nesta pasta e nunca devem ser publicados.

## Publicação
Em preparação após CI. Publicar pacote novo com API HTTPS real e sem o servidor/configuração QA; esta etapa recompila a app, ao contrário das alterações institucionais anteriores. Sem migrações, sem publicação de API, sem merge automático.

## Resultado final
- Código 2d40824abad0b4e840dd8b7298dfd5ab1d230878 no ramo feature/workspace-header-approved; PR https://github.com/Schoolgether-PAP/SchoolGether/pull/27 aberto, sem merge.
- CI 47347964050 aprovado. Pacote de produção novo em release/site, sem o modo Development nem o servidor/contas QA.
- Publicado em gh-pages ee5490bb37350450c6868a1669cbd2c04b235343; Pages 47348350827 aprovado.
- Verificação pública em 04/12 às 14:11 UTC: manifesto correto, site inicial/planos/fundo/adesão preservados, CSS novo disponível, configuração API HTTPS real, health e ready 200.
- Aplicação publicada abriu o login no navegador sem erro. Os quatro painéis autenticados foram verificados no ambiente local controlado; não foi iniciada sessão de produção para o teste.
- Ligação: https://schoolgether-pap.github.io/SchoolGether/app/?view=entrar&v=20261204-panel.
