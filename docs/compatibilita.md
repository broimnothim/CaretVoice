# Compatibilità della versione 0.2.0

## Nuove verifiche

| Prova | Risultato osservato |
| --- | --- |
| Brave 159.1.101.66, barra degli indirizzi | Verificata la scrittura al cursore in un profilo isolato. Con audio sintetico al posto del microfono, il testo nella barra dopo la trascrizione di Whisper coincideva con il risultato nel pannello. Nessun Invio. |
| Animazione | Un movimento simulato sulla finestra WPF ha raggiunto il punto richiesto. Scala e inclinazione sono tornate a riposo e il ciclo di rendering si è fermato. |

Se la destinazione non è più verificabile, seleziona il campo e premi **Insert** sulla capsula. L’app non inserisce testo automaticamente in un altro campo. Se parti dal pannello con il cursore ancora su CaretVoice, seleziona prima di fermarti il campo in cui vuoi scrivere.

## Verifiche iniziali della versione 0.1.0

Prove locali su Windows 11 Pro Insider Preview x64 con Intel Core i5-4590. I test di inserimento usano dati sintetici. Le prove distinguono il riconoscimento dalla digitazione.

| Prova | Risultato osservato |
| --- | --- |
| Casella WinForms | Ricevuto “Caffè e tè!” tramite SendInput, accenti compresi. |
| Cambio di campo | La scrittura nel secondo campo è stata bloccata. |
| Password WinForms | Il campo segnalato come protetto è stato escluso. |
| Chrome 159.0.8154.59 | Ricevuta la frase accentata in una textarea e in un editor contenteditable su una pagina locale. |
| Edge 160.0.4443.21 | Prova inconcludente. Il test non ha acquisito il focus della finestra di prova. |
| Avvio del pannello | Registrazione della scorciatoia riuscita. Rilevato un dispositivo audio. |
| WAV italiano sintetico | Entrambi i modelli hanno riconosciuto “stazione”. Small ha restituito meglio la frase, ma ha sbagliato l’orario. La prova sul binario portatile ha prodotto testo con codice di uscita 0. |
| Microfono fisico | Registrazione reale ancora da verificare. |
| ChatGPT, Claude, Gemini, applicazioni di messaggistica | Nessun test diretto sui servizi. L’esito nei singoli editor dipende dal loro supporto per l’accessibilità e la digitazione simulata. |

## Come estendere la verifica

Apri [prova.html](prova.html) dal disco, poi ripeti in una bozza vuota nell’app che vuoi verificare. Non inviare il messaggio. Prova sia la scorciatoia sia il pulsante flottante. Segnala versione, tipo di editor, percorso seguito, comparsa del testo nel campo e disponibilità del risultato nel pannello. Usa solo frasi inventate.

La dettatura non è in streaming. I tempi possono aumentare sensibilmente su processori occupati. Il rilevatore di livello scarta silenzio e impulsi brevi, ma rumore e musica possono ancora produrre parole spurie.
