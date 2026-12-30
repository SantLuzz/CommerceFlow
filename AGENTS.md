# Orientações para agentes no CommerceFlow

## Forma de trabalho solicitada pelo mantenedor

- Para cada nova tarefa passada pelo mantenedor, o agente principal deve designar
  um subagente responsável pela execução, escolhendo a quantidade de agentes e
  o nível de esforço conforme a complexidade da tarefa.
- O agente principal acompanha a execução, revisa as alterações e valida o
  resultado antes de responder ao mantenedor.
- Evitar agentes extras quando não houver subtarefas independentes.
- Execute builds ou testes somente quando o mantenedor solicitar explicitamente.

## Contexto do projeto

- Leia `docs/README.md` para distinguir o estado atual da arquitetura alvo.
- Consulte `docs/ADR001 - Arquitetura inicial.md` antes de mudar decisões
  arquiteturais.
- Enums usam o prefixo `E`, como em `EOrderStatus`.
- Preserve alterações existentes no repositório que não pertençam à tarefa.
