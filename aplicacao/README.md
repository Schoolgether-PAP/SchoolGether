<p align="center">
  <img src="schoolgether/Resources/Images/mascote.png" alt="Mascote da SchoolGether, um sagui de óculos" width="140">
</p>

<h1 align="center">SchoolGether — Aplicação</h1>

<p align="center">A aplicação da SchoolGether para <strong>Android</strong> e <strong>Windows</strong>, feita em .NET MAUI.</p>

<p align="center">
  <img alt=".NET 10" src="https://img.shields.io/badge/.NET-10-512BD4">
  <img alt="MAUI" src="https://img.shields.io/badge/.NET%20MAUI-Android%20%7C%20Windows-3A6B4C">
  <img alt="Estado" src="https://img.shields.io/badge/estado-demonstração-6E9F4E">
</p>

---

## 📱 O que a aplicação faz

### 🎒 Aluno
- Turmas, disciplinas e resumo deslizante do dia
- Trabalhos feitos na app, com correção e estatísticas
- Disciplinas opcionais com código de acesso
- Materiais, biblioteca e **leitura offline protegida** (cifrada e sem capturas de ecrã)
- **Progresso académico**, competências, pontos, níveis, medalhas e sequências de dias
- **Portefólio** com credenciais verificáveis e avaliação dos materiais

### 👩‍🏫 Docente
- Criação de trabalhos, correção e notas dos alunos
- Avisos para as turmas e códigos das disciplinas opcionais

### 🏫 Instituição
- Gestão de alunos, professores e turmas
- Calendário escolar, planos e relatórios financeiros (fictícios)
- Partilha de materiais entre escolas, sanções e acesso assistido do suporte

### 🛟 Suporte
- Clientes, finanças, promoções, opiniões e logs técnicos

## 🖼️ Ecrãs

<p align="center">
  <img src="../docs/images/app-mockups/ecra-1-entrar.png" width="200" alt="Ecrã de entrada">
  <img src="../docs/images/app-mockups/ecra-2-hoje.png" width="200" alt="Ecrã de hoje">
  <img src="../docs/images/app-mockups/ecra-4-materiais.png" width="200" alt="Ecrã de materiais">
  <img src="../docs/images/app-mockups/ecra-6-progresso.png" width="200" alt="Ecrã de progresso">
</p>

## 🚀 Como executar

**Requisitos:** Visual Studio 2026 com a carga de trabalho *.NET Multi-platform App UI* e o SDK do .NET 10.

1. Abrir `aplicacao/schoolgether.slnx` no Visual Studio.
2. Escolher o destino **Android Emulator** ou **Windows Machine**.
3. Carregar em ▶.

Pela linha de comandos:

```powershell
cd aplicacao/schoolgether
dotnet build -f net10.0-android -t:Run
```

> As contas de demonstração são entregues à equipa fora do repositório. A app guarda apenas o hash das palavras-passe.

## 🗂️ Estrutura

| Pasta | Conteúdo |
|---|---|
| `schoolgether/Pages` | Ecrãs da aplicação |
| `schoolgether/Services` | Lógica e dados de demonstração |
| `schoolgether/Controls` | Cabeçalho, menu e peças visuais reutilizáveis |
| `schoolgether/Models` | Modelos de dados |
| `schoolgether/Resources` | Imagens, fontes, cores e estilos |
| `schoolgether/Platforms` | Código específico de Android, Windows e iOS |

## ⚠️ Nota

Esta é uma versão de demonstração para a PAP: os dados ficam guardados só no dispositivo e os valores financeiros são fictícios.
