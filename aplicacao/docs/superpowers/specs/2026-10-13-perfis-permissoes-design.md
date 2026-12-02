# SchoolGether — Perfis e permissões (design)

Data: 2026-10-13 · Estado: aprovado em conversa, a aguardar revisão do documento escrito

## 1. Objetivo

Definir como a app SchoolGether (.NET MAUI) distingue utilizadores por perfil: o que cada perfil vê, o que pode fazer e como o login decide a navegação. Este é o primeiro de dois passos; o segundo é o redesenho visual (secção 9).

Critério de sucesso: na demonstração da PAP, entrar como aluno mostra a navegação do aluno e entrar como docente mostra a navegação do docente, sem que a app exponha ações que o perfil não pode fazer.

## 2. Âmbito

**Dentro do âmbito:** perfis Aluno e Docente, separadores e permissões de cada um, fluxo de login, sessão no dispositivo, contas de demonstração.

**Fora do âmbito (nesta fase):**
- Administrador da instituição e administrador da plataforma. Existem nos dados de demonstração, sem ecrãs de gestão.
- Login externo (Google/Microsoft), previsto para a fase 3 do documento do projeto.
- Back-end real. A autenticação usa uma implementação de demonstração (secção 6).
- Regras de sincronização offline e estratégia de IDs, a decidir noutro passo.

## 3. Decisões tomadas

| Decisão | Escolha | Motivo |
|---|---|---|
| Perfis na demonstração | Aluno e Docente | O âmbito grande é o maior risco indicado no documento do projeto. |
| Navegação por perfil | Um Shell por perfil (`AlunoShell`, `DocenteShell`), escolhido após o login | Os dois perfis têm navegações diferentes; cada XAML fica simples e fácil de ler. |
| Um utilizador tem um só perfil | Sim, como no modelo de dados conceptual | Mantém o modelo simples. |
| Onde se aplicam as permissões | Na API; a app só escolhe o que mostrar | Esconder um botão não protege os dados. |

## 4. Separadores por perfil

**Aluno (`AlunoShell`)** — os 5 separadores atuais: Início, Biblioteca, Testes, Competências, Portefólio.

**Docente (`DocenteShell`)** — 4 separadores:
- Início
- Materiais: publicar e organizar por unidade curricular
- Testes: criar e corrigir
- Acompanhamento: evolução dos alunos por competência

Pressuposto: o docente define as competências de cada unidade curricular dentro de "Acompanhamento", sem separador próprio.

## 5. Permissões

| Ação | Aluno | Docente |
|---|---|---|
| Ver materiais da sua instituição | sim | sim |
| Publicar ou editar materiais | não | sim, só os seus |
| Fazer testes | sim | só pré-visualizar |
| Criar testes e ver correções | não | sim, nas suas unidades curriculares |
| Ver níveis de competência | só os seus | dos alunos das suas unidades curriculares |
| Portefólio | gere o seu | sem acesso, salvo ligação que o aluno partilhe |
| Avaliar materiais | sim, uma vez por material | só vê resumo e comentários anónimos |

Os níveis de competência (0 a 4) e a regra de privacidade do portefólio seguem o documento do projeto.

## 6. Login e sessão

Fluxo:
1. Ao abrir, a app procura uma sessão guardada no dispositivo (`SecureStorage`).
2. Sem sessão, mostra a `LoginPage` (e-mail e palavra-passe fornecidos pela escola).
3. A autenticação devolve um token com perfil, utilizador e instituição. A app guarda-o e abre o Shell do perfil.
4. "Terminar sessão" apaga a sessão e volta à `LoginPage`.

Componentes:

| Componente | Responsabilidade | Depende de |
|---|---|---|
| `IAuthService` / `AuthService` | Login e logout | API (mais tarde) |
| `DemoAuthService` | Implementação de `IAuthService` com 2 contas fictícias (um aluno, um docente), para desenvolver sem back-end | nada |
| `SessionService` | Guarda quem está autenticado (nome, perfil, instituição) e persiste a sessão | `SecureStorage` |
| `LoginPage` | Ecrã de entrada | `IAuthService`, `SessionService` |
| `App.xaml.cs` | Escolhe a primeira página: `LoginPage` ou o Shell do perfil | `SessionService` |

As contas de demonstração são fictícias, definidas só na implementação de demonstração, e nunca usadas fora dela.

Modo offline: sem ligação, a app abre com o último perfil guardado; a validade da sessão é confirmada na ligação seguinte.

## 7. Segurança

- A API valida o perfil do token em cada pedido e verifica que o docente só acede às suas unidades curriculares.
- A app usa o perfil apenas para escolher o Shell. Nenhuma regra de acesso depende só do cliente.
- O token fica em `SecureStorage`, nunca em ficheiros simples nem em preferências.

## 8. Testes

- Testes unitários de `SessionService` (guardar, ler e apagar sessão) e de `DemoAuthService` (conta válida, palavra-passe errada).
- Verificação manual: entrar como aluno e como docente e confirmar os separadores de cada um; terminar sessão e confirmar o regresso ao login.
- Requer um projeto de testes, que ainda não existe na solução.

## 9. Passo seguinte: redesenho visual

Aspeto a aplicar depois deste passo, com base na imagem de referência do utilizador: apenas o **layout** (cartões brancos arredondados, foto grande no topo, listas com avatar e ação, botão largo no fundo), mantendo a paleta laranja e castanho do logótipo. Será desenhado e aprovado separadamente.

Atualização de 2026-10-21: esta decisão foi substituída por `2026-10-21-aspeto-e-biblioteca-design.md`, que passa a paleta para as cores do logótipo novo (azul-marinho e rosa-claro) em vez do laranja.

## 10. Pontos em aberto

- Validade máxima de uma sessão offline (por exemplo, quantos dias).
- Regras de recuperação de palavra-passe e primeiro acesso.
- Onde fica o acesso às Definições e ao Stand, a decidir no redesenho visual.
