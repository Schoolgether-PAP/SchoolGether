# Estado de colaboração — 08/12/2026

## Anexos nas tarefas e entregas — 08/12, verificados localmente

- O utilizador aprovou um ficheiro no enunciado e um na resposta; o aluno substitui em rascunho e a entrega fixa o conteúdo. Implementados API/site, entrega só com ficheiro e downloads privados. Materiais, enunciados e respostas partilham a quota de 100 MiB por instituição, com projeções de uso entre módulos e reconciliação de referências.
- 108 testes ApiClient, 74 Web, 4 de domínio focados e 19 HTTP/armazenamento/regressão aprovados. API e Web Release sem erros/avisos; modelo EF sem alterações pendentes. MySQL temporário confirmou preservação de tarefas/respostas/feedback anteriores e quota concorrente entre um material docente e uma resposta de aluno. Revisão independente sem bloqueadores após corrigir edição de texto durante envio.
- Migração local 20261208201107_CourseworkFiles. Sem publicação nem alteração da base online, sem novos ecrãs MAUI; demonstração visual e verificações de alojamento continuam pendentes.
- Funcionamento: docs/coursework-files.md; registo: registos/2026-12-08-anexos-tarefas-codex.md. Próximo: demonstração visual/publicação das funcionalidades prontas; depois avaliação configurável.

## Anexos privados nos materiais — 08/12, verificados localmente

- Implementados anexos nos materiais: PDF/DOCX/XLSX/PPTX/PNG/JPEG/WebP, 10 MiB por ficheiro e 100 MiB por instituição; um anexo imutável por material. Download autenticado por contexto académico e publicação, quota concorrente, validação ZIP/XML, recuperação de envio e reconciliação de órfãos.
- 107 testes ApiClient, 72 Web, 2 de domínio focados e 17 HTTP/armazenamento aprovados; API/Web Release sem erros. MySQL temporário confirmou migração preservando material anterior, quota entre dois docentes, arquivo e acesso privado. Modelo EF sem diferenças pendentes. Revisão independente sem bloqueadores após correções.
- Feature desativada por omissão. Sem publicação, alteração da base online, ecrãs MAUI ou anexos nas tarefas nesta entrega. Demonstração visual no navegador e validações de alojamento ainda pendentes.
- Funcionamento/instalação: docs/learning-material-files.md; registo: registos/2026-12-08-ficheiros-materiais-codex.md. Próximo: validar publicação e avançar anexos nas tarefas/entregas.

## Chat, tarefas e contas simultâneas — 06/12, verificados localmente

- Implementados no ramo `feature/workspace-filters-accounts`: arquivo de contas, Chat privado com pesquisa, tarefas por disciplina e entregas/feedback em texto. Revisões/correções concluídas, sem publicação ou migração de produção.
- Verificação final: 105 testes ApiClient, 69 Web, 7 Node; testes focados de domínio/HTTP e os dois cenários MySQL temporários aprovados. Migração `20261206143509_ChatAndCoursework` gera cinco tabelas novas; modelo EF sem diferenças pendentes.
- Demonstração com contas fictícias verificou contas simultâneas, troca/restauro/saída individual, pesquisa e troca de mensagens com atualização automática, tarefa publicada, entrega fixa e feedback. Vista móvel a 390 px sem overflow; computador a 1280 px. Lista após saída e validação do prazo corrigidas e repetidas no navegador.
- Fonte `707cdc4` enviada; PR [#28](https://github.com/Schoolgether-PAP/SchoolGether/pull/28) para `feature/workspace-header-approved`, sem merge. CI nas verificações da PR.
- Funcionamento: `docs/chat-coursework-accounts.md`; plano: `docs/superpowers/plans/2026-12-06-chat-tasks-accounts.md`; evidência/limites: `registos/2026-12-06-chat-tarefas-contas-codex.md`. Ecrãs nativos MAUI fora desta etapa Web; contratos/API partilhados.

## Anos letivos e próximo âmbito — 04/12

- Seletores de ano implementados em Turmas/Materiais/Planificações; 27 testes e revisão aprovados, duas consultas locais verificadas. As decisões então pendentes para Contas/Chat/Tarefas foram aprovadas em 06/12, conforme secção acima. Sem nova publicação da app. Registo: registos/2026-12-04-filtros-anos-contas-chat-tarefas-codex.md.

## Painéis com topo integrado — 04/12

- Aprovada a proposta docente, sem recolher menu e com nomes visíveis. Visual aplicado a professor/aluno/instituição/plataforma, com menus reais de perfil/saída/tema. Web Release e 20 testes aprovados; quatro perfis e mobile verificados com API local controlada. Revisão sem pendências após corrigir favoritos com preferência recolhida. Código 2d40824, CI 47347964050 e revisão aprovados. Publicado em gh-pages ee5490b; Pages 47348350827 aprovado. Recursos/login públicos e API health/ready 200 verificados. PR #27 aberto sem merge; ver registos/2026-12-04-paineis-topo-integrado-codex.md.

## Notas públicas aprovadas e páginas consistentes — 04/12

- Demonstração local aprovada para GitHub. CTAs destacados, entrar explícito, cabeçalho sem pesquisa e sem Serviços, planos uniformes e contraste corrigido. Empresa/Contacto/Privacidade usam a identidade da versão 2. Web Release e 18 vistas locais/online aprovados. Revisão concluída; código 9bec22c e CI 47341676215 aprovados. Publicado em gh-pages f58fe5d; Pages 47342134554 aprovado. PR #26 sem merge. Registo: registos/2026-12-04-notas-publicas-codex.md.

## Publicação da versão 2 como página inicial — 04/12

- O utilizador pediu subir a versão 2 aprovada. Marketing/index.html passa a usar Presença, sem comparação nem título de protótipo. Privacidade pública e caminhos de recursos/search/contactos/login ajustados; âncoras antigas preservadas.
- Fonte partilhada com os modelos; apenas site público será publicado, mantendo a app existente com appSourceCommit separado no manifesto. Web Release e seis vistas/fluxos locais aprovados. Revisão concluída e CI 47315466181 aprovado. Código 404c22b publicado em gh-pages bd8601c; Pages 47315915127 aprovado. Seis vistas e fluxos online aprovados; API health/ready 200. PR #26 pronto para revisão, sem merge. Registo: registos/2026-12-04-publicacao-homepage-v2-codex.md.

## Cor dos recursos do modelo 2 — 03/12

- A pedido do utilizador, secção e folha interna de recursos usam #FFFCF7 no tema claro; tema escuro preservado. Quatro vistas Chromium aprovadas e Web Release aprovado. Código 247ab85 e CI 47106977045 aprovados, revisão sem achados. Publicado em gh-pages 5106ed5, Pages 47107425709 aprovado. Quatro vistas online confirmaram a cor exata. PR #26 sem merge. Registo: registos/2026-12-03-cor-recursos-modelo-2-codex.md.

## Carrossel automático sem controlos — 03/12

- Pedido posterior explícito: modelo 2 inicia automaticamente e não tem botão de reprodução/pausa, incluindo em sistema com movimento reduzido. Modelos 1/3 conservam comportamento anterior.
- Oito combinações Chromium aprovadas com deslocamento real medido; Web Release aprovado. Código c950873, revisão sem achados e CI 47103672780 aprovado. Publicado em gh-pages 333c2e1, Pages 47104170859 aprovado. Oito combinações verificadas no site público, com reprodução automática real sem controlos. PR #26 sem merge. Registo: registos/2026-12-03-autoplay-modelo-2-codex.md.

## Ajustes da opção escolhida — 03/12

- O utilizador escolheu a opção 2 e pediu faixa automática flutuante, enquadramento da cabeça e botões arredondados. Ajustados os recursos do modelo 2; controlo de reprodução em movimento reduzido corrigido em todos os modelos.
- Dez vistas Chromium e movimento/pausa reais verificados; Web Release aprovado. Revisão concluída com correções de pausa/foco verificadas. Código final 642d91d e CI 47100307422 aprovados; publicado em gh-pages 4385ffa, Pages 47100851908 aprovado. Dez vistas/movimento real verificados no site público. PR #26 sem merge. Registo: registos/2026-12-03-ajustes-modelo-2-codex.md.

## Três propostas de página inicial — 03/12

- Em feature/homepage-three-models, pasta Marketing/modelos: Ligação, Presença e Horizonte, galeria, pesquisa, carrossel, planos, FAQ e rodapé. Propostas para escolha do utilizador; a página inicial ativa continua a anterior.
- Recursos da marca reutilizados, fotografia de parceria gerada e ícones Lucide locais com licença. Escolas com nomes/símbolos conceptuais autorizados e identificados; sem depoimentos fabricados.
- 24 vistas Chromium e interações verificadas; Web Release aprovado, zero avisos/erros. Revisão independente concluída e correção tablet aplicada. Código 83ca1d4 e PR #26 em rascunho, sem merge. CI 47096970685 aprovado; modelos publicados em gh-pages faf8de1, Pages 47097465457 aprovado. Galeria /SchoolGether/modelos/ e 24 vistas online/interações verificadas. Manifesto principal mantém cbae588. Aguardar escolha do modelo. Registo: registos/2026-12-03-tres-modelos-inicial-codex.md.

## Hierarquia e fundos das secções — 02/12

- Corrigidos o destaque de tamanho exclusivo do link SchoolGether, o título menor de Serviços adicionais e o fundo aplicado apenas à grelha workflow. Temas passam a seguir os mesmos grupos de secções.
- Build Web e 16 vistas locais aprovados; revisão independente sem achados. Código cbae588 enviado, CI 46991464231 aprovado; publicado em gh-pages 5e2a4f6, Pages 46991855779 aprovado. Seis vistas no site público confirmaram títulos/menu uniformes e fundos corretos; login e health/ready verificados. PR #25 continua sem merge.
- Registo: registos/2026-12-02-hierarquia-seccoes-codex.md.

## Legibilidade e modo escuro público — 02/12

- Corrigida a diferença entre a página larga e os textos pequenos do calendário/rodapé. Escala pública fluida para computador/4K, mantendo o tamanho do navegador em telemóvel.
- Superfícies escuras mais neutras, eventos verdes/lilás escuros com texto claro, FAQ sem fundo redundante e rodapé menos saturado. Mantidos conteúdos e identidade da marca.
- Build Web Release aprovado; 16 vistas Chromium sem overflow/cortes/erros e contraste mínimo de 4,5:1 nos papéis verificados. API, painéis e base de dados não alterados.
- Código `a01decd` enviado, CI 46986659585 aprovado, revisão independente sem bloqueadores. GitHub Pages publica os artefactos `61d8636`, job 46987173472 aprovado. Manifesto/estilos/login e health/ready confirmados no endereço público; PR #25 ainda requer integração.
- Registo: `registos/2026-12-02-tipografia-tema-publico-codex.md`. Os parágrafos de 01/12 abaixo conservam o histórico; a versão pública atual é a indicada nesta secção.

## Versão atual publicada — 01/12

- GitHub Pages publica agora `20319c7` (artefactos `c79af97`, job `46765891118` aprovado). Inclui modelo 5, temas/ícones, layout amplo, logótipo transparente e novo login.
- Link do README conserva https://schoolgether-pap.github.io/SchoolGether/. O problema era o ramo gh-pages ainda servir o código de novembro; não era um redirecionamento incorreto.
- CI do código `46764785784` aprovado e revisão independente concluída. Test-PublicDeployment passou; recursos novos 200, WASM idêntico ao pacote, health/ready 200. Sem alterações da API ou da base de dados.
- PR #24 já tinha sido integrado antes dos últimos ajustes visuais. Esses ajustes e este registo estão agora no PR #25 para `feature/learning-materials`; não continuar a apontar para o PR fechado como se recebesse novos commits.
- Registo: `registos/2026-12-01-publicacao-modelo-5-codex.md`. Nas próximas publicações, atualizar gh-pages e verificar manifesto antes de anunciar que o site online mudou.

## Layout amplo, logótipo e login — 01/12

- Removido o teto de largura do site público; introdução alinhada à esquerda, com grelhas e cartões a aproveitar a largura disponível. Textos conservam medida de leitura.
- Novo `schoolgether-badge.png`, exterior transparente/interior branco, preparado pela ferramenta de imagem. Original preservado; referências atualizadas no site, login e quatro painéis.
- Login redesenhado em duas áreas no desktop e uma coluna no móvel. Formulário, validação, acessibilidade e autenticação preservados; apenas conteúdo de apresentação, recursos e CSS alterados.
- 17 testes Web aprovados, pacote Release gerado e verificação visual em claro/escuro. Registo: `registos/2026-12-01-layout-amplo-login-codex.md`. Pré-visualização na porta 57643; publicação online separada.

## Tema escuro e seletor por ícones — 01/12

- Corrigidos conflitos entre preferências antigas e paleta nova: separação das secções, contraste dos eventos/mensagens e tokens do login/rodapé.
- Seletor substituído por ícone sol/lua/monitor no site público e componente partilhado dos painéis/login. Mantidos seletor nativo, nome acessível, foco, persistência e opções claro/escuro/automático; visível fora do menu móvel.
- Recursos alterados com versão no URL; servidor local sem cache para evitar mostrar ficheiros anteriores. Não altera cache ou regras da API publicada.
- Testes: 3 preferências JavaScript, 7 servidor local e 17 Web aprovados. Registo: `registos/2026-12-01-tema-escuro-icones-codex.md`.

## Login da pré-visualização local — 01/12

- Corrigida a comunicação da pré-visualização na porta 57643: o servidor estático chamava uma API cujo CORS não permitia essa origem local.
- Usar `scripts/preview_web.py` sobre a pasta pública `site` do pacote; ver `docs/local-preview.md`. API HTTPS fixa, apenas loopback, sem alterações do CORS ou autenticação publicados.
- Seis testes aprovados e resposta real 401 no navegador com conta inexistente; entrada numa conta real aguarda nova tentativa do utilizador. Não guardar palavras-passe.
- Registo: `registos/2026-12-01-login-preview-codex.md`. Suporte em tempo real não validado nesta correção.

## Integração visual do modelo 5 — 01/12

- Ramo `feature/teams-workspace-model-5`, baseado em `origin/feature/learning-materials` b2c0369 (PR #22 integrado). Não contém novas migrações nem alterações da API.
- Modelo 5 da segunda série aprovado pelo utilizador: nova paleta roxa/verde, logótipo SchoolGether, cabeçalho roxo, menu escurecido com separadores e área de trabalho ampla nos quatro perfis. O site público conserva estrutura, textos, preços e percursos; muda a identidade de cor e o logótipo do produto.
- Turmas de professores/alunos usam apenas contextos autorizados devolvidos pela API. Cartões abrem detalhe de curso/ano/disciplinas reais. Não são inventadas contagens de alunos, participantes ou publicações.
- Ações de materiais/planificações abrem a área geral do ano letivo; a disciplina é pré-selecionada apenas ao criar, se continuar autorizada. Pedidos incertos têm prioridade sobre esta preferência e mantêm o protocolo de repetição existente.
- Chat, tarefas, publicações e notificações gerais continuam sem backend. Os respetivos ecrãs indicam a indisponibilidade apenas quando abertos. Não levar as simulações/localStorage do protótipo para produção nem confundir o chat escolar com o suporte existente.
- Validação: 17 testes Web aprovados, build Release sem avisos/erros; inspeção do Blazor publicado localmente com respostas HTTP controladas nos quatro perfis, temas claro/escuro e largura 390px. Estes ensaios não provam uma publicação online nem o funcionamento de APIs simuladas.
- Plano: `docs/superpowers/plans/2026-12-01-teams-workspace-model-5.md`; registo: `registos/2026-12-01-modelo-5-teams-codex.md`.
- Próximo incremento funcional: especificar e implementar permissões/persistência do chat e das atividades/entregas/feedback; depois ligar os ecrãs correspondentes. A publicação Web deve ser confirmada separadamente do commit/merge, conforme o procedimento existente.

Desenvolvimento retomado por pedido do utilizador. Este ficheiro descreve o estado atual; os registos datados conservam o histórico e os limites de cada entrega.

## Publicação confirmada — 27/11

- API win-x86 publicada; health/ready 200 e três perfis existentes verificados, sem contas adicionais. A manutenção terminou.
- TiDB tem 17 migrações, incluindo InstitutionSignupContacts; 2 instituições e 7 contas preservadas. Cópias privadas verificadas.
- GitHub Pages publicado em gh-pages 19c2e69, a partir de código 8309e21; job remoto concluído com sucesso. Confirmados estilos, mensagem removida e recursos da adesão.
- Registo: registos/2026-11-27-publicacao-adesao-codex.md. PR #22 contém a borda que ficou fora do merge #21 e o registo final.
- Um merge não publica automaticamente. Executar scripts/Test-PublicDeployment.ps1 com o SHA esperado após a publicação e confirmar API/base/site separadamente.

## Base de trabalho

- Repositório: https://github.com/Schoolgether-PAP/SchoolGether
- Ramo atual: `fix/publish-signup-checkout`, baseado no merge #21 `8d0ad87`, com ajuste das bordas `8309e21`.
- Não partir do main antigo para continuar estes módulos. Usar um ramo próprio sobre a entrega atual, confirmar `git status` e consultar os PR antes de editar.
- PR destas correções: https://github.com/Schoolgether-PAP/SchoolGether/pull/20, destino feature/learning-materials.
- O PR #19 continua a representar o checkpoint anterior `feature/school-workspaces` → `feature/site-ligacao`. Estas correções não reescrevem nem integram automaticamente esse PR.
- Atualização concorrente do colega integrada: bdc49ae (reutilização dos tokens de aluno/administrador no teste; mantida esta solução) e 7678db1 (registo do respetivo CI verde). Preservado o registo original do colega.
- Histórico: `014bd01` adesão; `c54b165` regras de avaliação; `d70779a` calendário, inscrições e planificações; `1f48b11` checkpoint; `9ff7277` migração e menu dos materiais.

## Adesão e pagamento simulado — 26/11

- Novo percurso de cinco passos: plano, instituição, responsável, pagamento simulado e confirmação. Os contactos institucionais são validados e guardados na mesma transação da conta.
- Migração `20261126094610_InstitutionSignupContacts`: sete campos opcionais para compatibilidade com instituições antigas. Aplicada ao TiDB online na publicação confirmada em 27/11.
- API: 351 aprovados/13 excluídos; domínio: 119; aplicação: 7; ApiClient: 93; Web: 10. MySQL temporário: Onboarding 1/1 aprovado.
- Pagamento sem cartão, IBAN, referência pagável, fatura ou cobrança. Preferência de pagamento apenas visual, não persistida. Verificação de e-mail ainda indisponível, indicada junto do campo.
- Textos públicos revistos; ficheiros, comunicação e manutenção identificados como funcionalidades em desenvolvimento.
- Revisão independente sem pendências após corrigir o estado do módulo de manutenção. Navegador local: criação/entrada com API fictícia e disposição móvel a 390 px.
- Registo completo: `registos/2026-11-26-adesao-pagamento-codex.md`. Entrega publicada em 27/11; ver o registo da publicação.

## Implementado

1. Adesão completa: instituição, primeiro administrador, ano letivo, perfil e subscrição na mesma transação; sem cobrança real e registo público desativado por omissão.
2. Temas claro/escuro/sistema, menus recolhíveis e navegação móvel.
3. Calendário: propostas docentes, aprovação/publicação institucional e consulta de eventos publicados pelos alunos; Lisboa/UTC, auditoria e versões.
4. Inscrições de alunos e atribuições docentes com cancelamento/restauro. Já estão neste percurso, não dependem de um ramo remoto separado.
5. Contextos pedagógicos filtrados pela atribuição/inscrição ativa e pela instituição.
6. Planificações privadas do professor: criar, consultar, editar e arquivar.
7. Materiais de texto/HTTPS: rascunhos, publicação, consulta pelos alunos inscritos e revogação de acesso. Migração `20261125140000_LearningMaterials`, snapshot e menus presentes desde `9ff7277`.
8. Suporte existente preservado; ativação/validação online pendente. Não confundir com manutenção escolar.

## Correções de 26/11

- O teste dos materiais reutiliza os tokens do aluno e do administrador: deixa de atingir o limite de autenticações. O limite de produção não foi alterado.
- Materiais e planificações só confirmam página/ano/resultados depois de uma resposta bem-sucedida. Uma falha não faz saltar páginas.
- Pedidos de criação conservam chave e conteúdo imutáveis durante mudanças de área na mesma sessão, incluindo cancelamento de um POST em curso. Reabrir recupera o formulário e repete o mesmo pedido.
- Atualizar o perfil mantém o pedido; terminar/mudar sessão ou identidade limpa-o. Não há gravação de conteúdos em armazenamento persistente do navegador.
- Saídas da aplicação com criação pendente têm proteção de navegação. O aviso externo permite ao utilizador abandonar; fechar/recarregar a página ou terminar a sessão perde o estado em memória. Não prometer recuperação entre sessões.
- Nova suite `SchoolGether.Web.Tests`, sem dependências externas adicionais, integrada na solução e no CI.
- Script MySQL com cenário `Materials` para ensaios descartáveis.

## Verificado nesta entrega

- Domínio: 119 aprovados; aplicação: 7; clientes HTTP: 93.
- API: 344 aprovados, 13 cenários MySQL excluídos na execução normal.
- Componentes Web: 8 aprovados, incluindo paginação, perda de resposta, desmontagem/reabertura, atualização de perfil e limpeza ao sair.
- Oracle MySQL 8 temporário: cenário Materials aprovado (1/1), com aplicação das migrações e verificação de publicação, revogação e isolamento.
- API e Web Release compiladas sem avisos/erros. EF confirmou correspondência entre modelo e migrações.
- Navegador local em vista estreita/modo escuro, com API fictícia: falha de paginação sem avanço; repetição para a página correta; criação com resposta 503; mudança para Perfil/Atualizar; recuperação e confirmação do mesmo material sem duplicado.
- Revisão independente encontrou perda de pedido em refresh de perfil; corrigida com regressões. Consultar o registo desta tarefa para o resultado final.

Não foi realizado ensaio no TiDB online, publicação, execução nativa MAUI ou inspeção visual global de todos os painéis. Testar MySQL não comprova todos os comportamentos de TiDB. O CI remoto desta correção deve ser consultado antes de integrar.

## Próxima sequência

1. Rever e integrar este incremento com a entrega dos materiais, coordenando os PR existentes. Confirmar CI remoto verde.
2. Implementar ficheiros privados dos materiais: autorização em cada transferência, validação, quotas, persistência e limpeza. Não reutilizar a limpeza de órfãos do suporte sem a adaptar.
3. Atividades, entregas e feedback privado. Configuração da avaliação por escola/percurso/turma e escala guardada na atividade; fontes oficiais em `docs/assessment-portugal.md`. Não impor 0–20 a todos nem converter percentagens automaticamente.
4. Desenvolver áreas pedagógicas MAUI. Web adaptável a telemóvel não substitui a app nativa.
5. Rever visualmente todos os percursos em desktop/móvel/temas, validar suporte operacional e preparar publicação com backup/restauro.

## Cuidados técnicos e publicação

- TiDB não suporta SERIALIZABLE. Preservar os bloqueios e verificações do diretório pedagógico, versões otimistas, isolamento e auditoria.
- DateOnly dos planos tem conversão explícita DateTime/date para o provider Oracle.
- Migrações de calendário/inscrições/planificações/materiais/contactos aplicadas ao TiDB; histórico confirmado com 17 migrações.
- Site: https://schoolgether-pap.github.io/SchoolGether/; API: https://schoolgether-api.runasp.net/. Base online: TiDB, não Aiven.
- Cópia privada da API anteriormente autorizada em `C:\PAP\artifacts\workspaces-production-2026-11-25\api-before`. Scripts privados e segredos ficam fora do GitHub.
- Distinguir implementado, testado, revisto, enviado, integrado e publicado. Nunca enviar palavras-passe, tokens, configurações de produção ou backups.

Registo deste incremento: `registos/2026-11-26-fiabilidade-pedagogica-codex.md`.
