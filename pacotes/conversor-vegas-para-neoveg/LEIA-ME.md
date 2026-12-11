# Conversor VEGAS para Neoveg

Leva um projeto do VEGAS Pro para o Neoveg. O script roda **dentro do VEGAS Pro**: lê o projeto aberto pela API pública de scripts do VEGAS e grava um arquivo OpenTimelineIO (`.otio`) ao lado do projeto. O Neoveg abre esse arquivo em **Arquivo > Importar OpenTimelineIO (.otio)...**, ou arrastando o arquivo para a timeline.

O Neoveg não abre o `.veg` diretamente: o formato é fechado, sem especificação pública. Por isso a conversão passa pelo próprio VEGAS.

## Qual arquivo usar

| Versão do VEGAS | Arquivo |
| --- | --- |
| VEGAS Pro 14 ou mais novo | `ConversorVegasParaNeoveg.cs` |
| Vegas Pro 8 a 13 (Sony) | `ConversorVegasParaNeoveg_Vegas13.cs` |

Os dois fazem a mesma coisa; só muda o nome da API (`ScriptPortal.Vegas` ou `Sony.Vegas`).

## Como usar

1. No Neoveg, aba **Loja**, clique em **Abrir pasta da loja** e entre em `conversor-vegas-para-neoveg`.
2. Copie o arquivo da sua versão para a pasta `Documentos\Vegas Script Menu` (crie a pasta se ela não existir) e reabra o VEGAS.
3. No VEGAS, abra o projeto e use **Ferramentas > Script > ConversorVegasParaNeoveg**.
4. O arquivo `.otio` fica ao lado do `.veg`, com o mesmo nome. Se o projeto ainda não foi salvo, o script pergunta onde gravar.
5. No Neoveg, **Arquivo > Importar OpenTimelineIO (.otio)...** e escolha o `.otio`.

Pelo botão **Executar** da Loja o script roda no Neoveg e só mostra estas instruções.

## O que é convertido

- Trilhas de vídeo e de áudio, na ordem, com nome, mudo e solo.
- Eventos: posição, duração, trecho da mídia (offset do take ativo), velocidade, fade de entrada e de saída, mudo e travado.
- Eventos sobrepostos na mesma trilha viram crossfade.
- Marcadores.
- Formato do projeto: largura, altura, taxa de quadros e taxa de amostragem.
- Os tempos são gravados em unidades de 100 ns, sem arredondar para quadros.

## O que ainda não é convertido

- Efeitos (FX de vídeo e de áudio), envelopes, Pan/Crop, Track Motion e keyframes.
- Mídia gerada (texto, cor sólida, geradores): entra como mídia ausente, com o nome do evento.
- Takes que não são o ativo, regiões, barramentos e níveis/pan das trilhas.
- Curvas dos fades (entram com a curva padrão).

## Requisitos

- VEGAS Pro 8 ou mais novo com scripts habilitados.
- Neoveg 0.5.0 ou mais novo. Versões anteriores importam o `.otio`, mas sem fades, mudo, solo e travado.

## Licença

`MIT OR Apache-2.0`. Obra original dos contribuidores do Neoveg, escrita a partir da documentação pública da API de scripts do VEGAS e da especificação do OpenTimelineIO.
