# 2026-12-07 — Instituição, suporte, qualidade e privacidade

- Autor humano / ferramenta de IA: equipa SchoolGether / Claude Code
- Ramo e commit de base: `feature/aplicacao-maui`
- Pedido / objetivo: fazer os pontos 2 a 4 da lista do que falta. São eles: (2) rever a área da instituição e a do suporte, (3) qualidade (testes, tema escuro, acessibilidade, Windows) e (4) segurança e privacidade.
- Estado: concluído (com limitações, ver abaixo)
- PR, se existir: o mesmo do ramo `feature/aplicacao-maui`

## Alterações e razão

### Instituição e suporte

1. **Pedidos de ajuda** (rota `Ajuda`).
   - O aluno, o docente e a instituição podem pedir ajuda ao suporte, escolhendo uma categoria.
   - O pedido leva informação técnica: o dispositivo e os últimos erros do registo.
   - O suporte tem um separador novo, «Pedidos», onde vê os números, filtra por «Por responder», responde e fecha os pedidos.
   - Quem pediu vê a conversa. O menu mostra o número de respostas novas e, no suporte, o número de pedidos por responder.
2. **Desempenho da escola** (rota `DesempenhoEscola`), para a instituição. A página mostra:
   - números gerais;
   - cada turma, com «ainda sem trabalhos» quando não há trabalhos;
   - cada disciplina;
   - as correções em atraso por professor;
   - os alunos em risco (média abaixo de 9,5 ou 2 ou mais trabalhos em falta).

   Tudo pode ser exportado em CSV. O painel tem um cartão novo com o resumo.
3. **Calendário da direção.** A instituição tem o calendário no menu e pode criar eventos. Esses eventos ficam logo publicados, sem precisar de aprovação.
4. **Exportar a lista de alunos** (CSV, com o filtro e a pesquisa atuais).

### Qualidade

5. **Testes automáticos.**
   - As regras puras passaram para `Services/Regras.cs`: média, alunos em risco, prazos, lembretes, chave por conta, CSV e percentagem.
   - Há cerca de 40 testes xUnit no projeto novo `schoolgether.Tests`, que também foi acrescentado à solução.
   - Os testes correm no GitHub Actions (`.github/workflows/testes-aplicacao.yml`).
6. **Acessibilidade.**
   - Os títulos são marcados como cabeçalhos.
   - Os botões têm uma descrição sem o emoji.
   - Os números têm uma descrição com o valor e a legenda, para leitores de ecrã.
7. **Datas.** Os seletores de data usam sempre o formato `dd/MM/yyyy`.
8. **Tema escuro.** Revisto nas páginas novas, sem problemas.

### Segurança e privacidade

9. **Dados locais cifrados.**
   - Os dados da app nas Preferences são cifrados com AES-256-GCM (`Services/Cofre.cs`).
   - A chave fica no SecureStorage, ou seja, no Keystore do Android.
   - Na primeira execução, os dados antigos são migrados uma vez.
10. **Política de privacidade** (rota `Privacidade`).
    - Na primeira entrada, cada conta tem de aceitar a política, que tem uma versão.
    - Quem não aceita sai da conta.
    - Na mesma página é possível exportar os meus dados (JSON) e apagar os meus dados. Apagar remove as notas, as entregas, os rascunhos, as dúvidas, o perfil e a aceitação, e depois termina a sessão.
11. **Sem cópia de segurança automática no Android** (`allowBackup="false"`), para os dados não saírem do dispositivo.

## Ficheiros

- `aplicacao/schoolgether/Services/Regras.cs`, `Cofre.cs`, `AjudaService.cs`, `PrivacidadeService.cs` — novos.
- `aplicacao/schoolgether/Pages/EscolaPages.cs` — novo: pedidos de ajuda, desempenho da escola, privacidade.
- `aplicacao/schoolgether.Tests/` — novo: projeto de testes.
- `aplicacao/schoolgether/Services/AlunoService.cs`, `ProfessorService.cs`, `PlataformaService.cs`, `TarefasService.cs`, `InstituicaoService.cs`, `EscolaService.cs`, `LembretesService.cs`, `PerfilService.cs` — passam a usar o cofre e as regras; acrescentam apagar e exportar dados.
- `aplicacao/schoolgether/Pages/SuportePage.cs`, `PainelPage.xaml.cs`, `AlunosPage.xaml.cs`, `CalendarioPage.xaml.cs`, `EventosManuaisPages.cs`, `DocentePages.cs`, `LoginPage.xaml.cs`, `IntroPage.xaml.cs` — ligações às funções novas.
- `aplicacao/schoolgether/Controls/MenuPage.cs`, `Controls/Ui.cs`, `AppShell.xaml.cs`, `App.xaml.cs`, `Resources/Styles/Styles.xaml`, `Platforms/Android/AndroidManifest.xml`, `schoolgether.slnx` — menu, rotas, migração, acessibilidade, formato das datas e backup.
- `.github/workflows/testes-aplicacao.yml` — novo: testes no GitHub Actions.

## Verificação

- `dotnet build -f net10.0-android` e o projeto de testes: compilam sem erros.
- No emulador, com as contas de demonstração:
  - aceitação da privacidade ao entrar (o botão de voltar fica bloqueado);
  - pedido de ajuda do aluno, respondido no suporte, com a resposta mostrada ao aluno;
  - dados guardados cifrados (prefixo `sg1:`) e dados antigos migrados;
  - cartão e página de desempenho;
  - evento criado pela direção e visível no calendário;
  - CSV da lista de alunos;
  - exportar os meus dados (JSON);
  - apagar os meus dados, com saída da conta;
  - tema escuro;
  - datas em `dd/MM/yyyy`.
- Não executado:
  - os testes no computador local, porque o Windows App Control bloqueia a DLL de testes (correm no GitHub Actions);
  - a versão Windows, que compila mas é bloqueada pelo mesmo motivo;
  - notificações reais;
  - anexar foto ou ficheiro;
  - contas reais da API.

## Limitações, falhas e trabalho pendente

Os ficheiros anexados às entregas (pasta `entregas` da app) ainda não são cifrados, só os dados nas Preferences. Os pedidos de ajuda só passam entre contas no mesmo dispositivo. Para funcionarem a sério, a API precisa de endpoints para eles. A política de privacidade é um texto de demonstração: antes de publicar, deve ser revista por um responsável da escola.

## Integração e publicação

Enviado para `feature/aplicacao-maui`. Revisão, integração e publicação: não realizado.

## Próximo passo

Confirmar que os testes passam no GitHub Actions. Cifrar os ficheiros das entregas. Criar na API os endpoints para os pedidos de ajuda.
