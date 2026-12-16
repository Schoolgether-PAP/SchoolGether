# Painéis administrativos e fotografias — Implementation Plan

**Goal:** Aplicar os comentários do utilizador aos painéis administrativos e permitir fotografias de perfil persistentes.
**Architecture:** Conservar Blazor/API, isolamento institucional e guardas de edição; dados e gráficos reais. Publicar API antes de Web quando necessário.
**Tech Stack:** .NET 10, Blazor WASM, EF/MySQL, armazenamento privado existente.
**Spec:** Pedidos e comentários do utilizador em 15/12/2026 nesta conversa.

## Global constraints
- Preservar master, contas e conteúdos. Não eliminar instituições por inferência.
- Sem alterações aos PNG dos logótipos ou aos seus fundos internos; fundo da secção claro para contraste.
- Perfil/definições na lateral para todos os papéis, fotografia própria autenticada, limite e formatos raster validados, persistência entre sessões.
- Listas pedidas contínuas, sem Anterior/Seguinte, ordem alfabética global incluindo páginas seguintes.
- Instituição: docentes e alunos separados; manter criação/permissões/recuperação.
- Retirar apenas a dica de fuso horário do formulário, mantendo validação e conversão Europe/Lisbon.

## Tasks
- [x] Instituição: AcademicCourses/CourseUnits e InstitutionMembers; carregar lista contínua com cancelamento e ordenação, usar cores do tema; separar docentes/alunos. Remover dica no SchoolCalendar. Testes focados de fluxo.
- [x] Plataforma: PlatformInstitutions lista contínua alfabética, Dashboard gráficos acessíveis de dados existentes; auditar e corrigir ações existentes de master (instituições, administradores, permissões, histórico, suporte). Testes focados; comunicar limites concretos.
- [x] Perfil/chrome: fotografia persistente própria em todos os papéis; API/ApiClient/estado UI com validação e autorização; sidebar nos três shells, remover favoritos/recents de master. Testes focados de validação, isolamento e navegação.
- [x] Página pública: fundo verde muito claro constante para logótipos pretos, texto escuro; PNG intactos.
- [ ] Revisão independente, suites afetadas, Release API/Web, publicar e conferir no site por papel. Entregar resultado e limites reais, sem alegar garantia absoluta.

## Review focus
- Mais de uma página deve continuar acessível e ordenada; filtros durante pedidos não podem misturar resultados.
- Contas suspensas ou de outra instituição não ganham acesso a fotografias ou administração.
- Upload inválido/excessivo não substitui fotografia anterior; erros recuperáveis ficam visíveis.
- Todos os shells mantêm menu móvel acessível e conteúdo visível ao abrir definições.
- Gráficos vazios ou sem histórico explicam o estado, sem contagens inventadas.

## Execution ledger
Ruling: avançar sem nova aprovação — o utilizador pediu aplicação no site e já autorizou o fluxo de publicação; conservar branch isolada feature/ux-correcoes-20261215.
Ruling: interpretar painel funcional como operações implementadas verificadas, sem criar módulos não pedidos ou prometer ausência universal de erros.
Ruling: não criar/alterar dados de produção para demonstrar funcionalidades destrutivas; usar integração local e leituras em produção.

Verificação: 214 testes Web, 40 testes API administrativos, 13 testes HTTP de fotografia e 2 testes ApiClient passaram. O CI identificou uma fixture antiga de navegação sem resposta para o novo endpoint de fotografia; foi atualizada para devolver 404 (conta sem fotografia), seguindo-se a suite Web completa verde. Revisão independente validou listas, recuperação e isolamento da fotografia por conta. Validação real de píxeis e admissão limitada antes de ler o upload corrigidas e testadas; revisão final sem P1/P2. Não há migrações novas.

Limite operacional: Support permanece desativado na configuração publicada, conforme os requisitos de ativação em docs/deployment.md. Os testes locais de autorização e tickets não substituem a validação completa do armazenamento e SignalR no alojamento. Não alegar disponibilidade integral desse módulo.
