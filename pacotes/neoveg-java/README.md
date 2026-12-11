# Neoveg Java (Java 25 LTS)

Extensão oficial para executar scripts **Java** diretamente no Neoveg, priorizando **Java 25 LTS (OpenJDK / Eclipse Temurin 25 LTS)** com fallback automático para JDK 21 / 17 / 11+.

## Por que Java 25 LTS?

- **Arquivos-fonte compactos (JEP 512):** escreva scripts curtos com `void main() throws Exception { ... }` sem boilerplate de classe.
- **Execução direta de `.java` (JEP 330 / JEP 458):** o Neoveg executa arquivos `.java` diretamente via `java --source 25`, sem precisar compilar manualmente com `javac` ou configurar Maven/Gradle.
- **Suporte a `.jar`:** pacotes compilados em `.jar` também podem ser executados.
- **SDK bidirecional integrado (`NeovegSdk`):** compilado e injetado automaticamente no classpath pela extensão, permitindo ler o projeto e aplicar edições na timeline dentro de um único bloco de **Desfazer/Refazer (`UndoBlock`)**.

## Exemplo rápido (Java 25 LTS)

```java
void main() throws Exception {
    var nv = NeovegSdk.connect();
    nv.addMarker(nv.cursorMs(), "Marcador Java 25 LTS");
    nv.showMessage("Projeto com " + nv.trackCount() + " trilhas!");
    nv.commit();
}
```

## Comandos adicionados em `Ferramentas > Extensões`

1. **Neoveg Java: Executar script (.java / .jar)...** — abre o seletor de script, mostra o JDK detectado, permite passar argumentos e aplica as ações retornadas na timeline.
2. **Neoveg Java: Criar modelo Java 25 LTS...** — gera `NeovegSdk.java` e `ExemploNeovegJava25.java` prontos para usar e editar na sua IDE.
3. **Neoveg Java: Diagnosticar JDK (Java 25 LTS)** — exibe o JDK detectado (`NEOVEG_JAVA_HOME`, `JAVA_HOME`, diretórios do sistema e `PATH`).

## Variáveis de ambiente fornecidas ao script

- `NEOVEG_PROJECT_JSON`: snapshot JSON UTF-8 completo do projeto (FPS, resolução, trilhas, eventos, marcadores, regiões, cursor e seleção).
- `NEOVEG_ACTIONS_FILE`: arquivo TSV onde `NeovegSdk.commit()` grava as ações (`ADD_MARKER`, `ADD_REGION`, `SET_CURSOR`, `SET_SELECTION`, `RENAME_EVENT`, `MOVE_EVENT`, `RESIZE_EVENT`, `SET_FADE`, `SET_MUTE`, `SET_SELECT`, `SPLIT_EVENT`, `MESSAGE`).
- `NEOVEG_JAVA_MAJOR`: versão principal do JDK selecionado (ex.: `25`).
- `NEOVEG_SDK_DIR`: pasta de cache onde `NeovegSdk.class` está disponível.
