# 2026-12-03 — «Onde posso melhorar» a partir do resumo

- Autor humano / ferramenta de IA: equipa SchoolGether / Claude Code
- Ramo e commit de base: `feature/aplicacao-maui`
- Pedido / objetivo: tocar no resumo e ver onde o aluno pode melhorar.
- Estado: concluído (falta verificar visualmente)
- PR, se existir: o mesmo do ramo `feature/aplicacao-maui`

## Alterações e razão

Nova página **«Onde posso melhorar»** (rota `Melhorar`), só para alunos. Usa os dados que a app já tem: as notas, os trabalhos feitos na app, os prazos, as competências e os dias de estudo.

- **Situação:** média geral, ponto forte, disciplina a melhorar e trabalhos por entregar ou atrasados.
- **Plano da semana:** até 4 ações concretas, geradas a partir dos dados:
  - entregar o trabalho atrasado ou urgente;
  - rever a disciplina mais fraca;
  - praticar a competência com menos domínio;
  - estudar todos os dias.
- **Disciplinas:** da mais fraca para a mais forte, com barra colorida (vermelho abaixo de 10, amarelo abaixo de 14, verde a partir de 14) e um conselho. Quando a média é inferior a 16, aparece um botão que abre o manual dessa disciplina na Biblioteca.
- **Competências a trabalhar:** as 4 com domínio abaixo de 65 %, com ligação às Conquistas.
- **Organização:** os próximos trabalhos com o prazo, a sequência de dias de estudo e uma ligação aos trabalhos.

Onde se abre:

- no Perfil, ao tocar no cartão «Resumo», que agora diz «🎯 Toca para ver onde podes melhorar ›»;
- na página inicial do aluno, no novo primeiro cartão do resumo deslizante, «🎯 Onde posso melhorar».

## Ficheiros

- `aplicacao/schoolgether/Pages/MelhorarPage.cs` — novo.
- `aplicacao/schoolgether/Pages/PerfilPage.xaml(.cs)` — o resumo pode ser tocado.
- `aplicacao/schoolgether/Pages/TurmasPage.xaml.cs` — cartão novo no resumo deslizante.
- `aplicacao/schoolgether/AppShell.xaml.cs` — rota `Melhorar`.

## Verificação

- `dotnet build -f net10.0-android`: sem erros.
- Não executado: verificação no emulador. O emulador fechou-se duas vezes logo depois de arrancar, sem registo de falha nesse período. Versão Windows também não testada.

## Limitações, falhas e trabalho pendente

As sugestões são regras simples sobre os dados de demonstração, não uma análise feita pelo professor. Com notas reais da API, a análise passará a usar esses dados.

## Integração e publicação

Enviado para `feature/aplicacao-maui`. Revisão, integração e publicação: não realizado.

## Próximo passo

Abrir a app como aluno, tocar no resumo (Perfil ou página inicial) e confirmar o aspeto da página.
