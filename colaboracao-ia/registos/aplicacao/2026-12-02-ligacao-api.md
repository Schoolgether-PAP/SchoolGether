# 2026-12-02 — Ligar a aplicação à API e à base de dados

- Autor humano / ferramenta de IA: equipa SchoolGether / Claude Code
- Ramo e commit de base: `feature/aplicacao-maui`
- Pedido / objetivo: a app passa a usar a base de dados através da API e ganha uma pasta própria de registos.
- Estado: concluído em parte (falta testar o login com uma conta real)
- PR, se existir: o mesmo do ramo `feature/aplicacao-maui`

## Alterações e razão

A app não liga diretamente à base de dados. Segue a arquitetura do projeto e usa a API publicada em `https://schoolgether-api.runasp.net/` (base TiDB), tal como o site.

- **Login:** os emails que não terminam em `@exemplo.test` entram por `POST /api/v1/identity/login`. Os papéis da API passam a perfis da app: Student → aluno, Teacher → docente, InstitutionAdmin → instituição, PlatformAdmin → suporte. As contas `@exemplo.test` continuam a funcionar sem internet, para demonstrações.
- **Sessão:** o access token fica só em memória. O refresh token fica no `SecureStorage`, com a chave `schoolgether.refresh-token`, como na app de `src/Clients`. Quando o acesso expira, é renovado com `/refresh`. Ao abrir a app, a conta é confirmada com `/me`.
- **Saída:** terminar sessão chama `/logout` e apaga o refresh token.
- **Contas da instituição:** na página Alunos, uma conta InstitutionAdmin vê o cartão «Contas na base de dados», carregado de `GET /api/v1/identity/users`.
- **Mensagens:** a app mostra mensagens próprias para falta de ligação, demasiadas tentativas (HTTP 429) e erro do servidor.

As turmas, os trabalhos, os materiais e as outras áreas continuam com dados locais de demonstração. A API ainda não tem endpoints para estes dados usados pela app.

## Ficheiros

- `aplicacao/schoolgether/Services/ApiService.cs` — novo: cliente da API (login, renovação, conta, membros e saída).
- `aplicacao/schoolgether/Pages/LoginPage.xaml.cs` — login pela API para contas reais.
- `aplicacao/schoolgether/Services/SessionService.cs` — terminar sessão também termina na API.
- `aplicacao/schoolgether/App.xaml.cs` — confirma a conta na API ao abrir a app.
- `aplicacao/schoolgether/Pages/AlunosPage.xaml.cs` — cartão com as contas da instituição vindas da API.
- `colaboracao-ia/registos/aplicacao/` — nova pasta de registos da app, com índice.

## Verificação

- `dotnet build -f net10.0-android`: sem erros.
- `GET /api/v1/health` na API publicada: `Healthy`.
- `POST /api/v1/identity/login` com uma conta inventada `@exemplo.test`: HTTP 401, como esperado.
- App instalada no emulador Android.
- Não executado: login com uma conta real. A IA não introduz palavras-passe de serviços online, por isso tem de ser feito por uma pessoa da equipa. Também não foram testadas a versão Windows, a renovação do token depois de expirar nem a lista de membros com dados reais.

## Limitações, falhas e trabalho pendente

- Só o login, a conta e a lista de membros vêm da base de dados.
- Sem internet, as contas reais não conseguem entrar. A sessão guardada mantém-se até o servidor recusar a renovação.
- A app usa os modelos da API copiados localmente e não o projeto partilhado `SchoolGether.Contracts`. A equipa deve decidir se junta as duas apps móveis.

## Integração e publicação

Enviado para `feature/aplicacao-maui`. Revisão, integração e publicação: não realizado.

## Próximo passo

Uma pessoa da equipa entra na app com uma conta real da base de dados e confirma o perfil e, numa conta de instituição, a lista de contas.
