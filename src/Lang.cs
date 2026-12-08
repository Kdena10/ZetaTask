// Zeta Task - UI strings in Portuguese, English and Spanish
using System;
using System.Collections.Generic;
using System.Globalization;

namespace ZetaTask
{
    static class L
    {
        public static readonly string[] Names = { "Português", "English", "Español" };
        public static int Current = Detect();

        static int Detect()
        {
            string c = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            if (c == "pt") return 0;
            if (c == "es") return 2;
            return 1;
        }

        public static CultureInfo Culture
        {
            get { return CultureInfo.GetCultureInfo(Current == 0 ? "pt-BR" : Current == 2 ? "es-ES" : "en-US"); }
        }

        public static string T(string key)
        {
            string[] v;
            if (!S.TryGetValue(key, out v)) return key;
            return v[Math.Max(0, Math.Min(v.Length - 1, Current))];
        }

        public static string T(string key, object a) { return string.Format(T(key), a); }
        public static string T(string key, object a, object b) { return string.Format(T(key), a, b); }

        static readonly Dictionary<string, string[]> S = new Dictionary<string, string[]>
        {
            { "app.subtitle", new[] { "gravador de macros · mouse e teclado", "macro recorder · mouse & keyboard", "grabador de macros · ratón y teclado" } },

            { "tip.compact", new[] { "Modo compacto", "Compact mode", "Modo compacto" } },
            { "tip.expand", new[] { "Voltar ao modo completo", "Back to full mode", "Volver al modo completo" } },
            { "tip.min", new[] { "Minimizar", "Minimize", "Minimizar" } },
            { "tip.close", new[] { "Fechar", "Close", "Cerrar" } },
            { "tab.home", new[] { "Início", "Home", "Inicio" } },
            { "tab.lib", new[] { "Biblioteca", "Library", "Biblioteca" } },
            { "tab.set", new[] { "Ajustes", "Settings", "Ajustes" } },

            { "btn.rec", new[] { "Gravar", "Record", "Grabar" } },
            { "btn.recstop", new[] { "Parar gravação", "Stop recording", "Detener grabación" } },
            { "btn.play", new[] { "Reproduzir", "Play", "Reproducir" } },
            { "btn.stop", new[] { "Parar", "Stop", "Detener" } },
            { "btn.in", new[] { "Em {0}…", "In {0}…", "En {0}…" } },
            { "btn.save", new[] { "Salvar", "Save", "Guardar" } },
            { "btn.copycode", new[] { "Copiar código", "Copy code", "Copiar código" } },
            { "btn.pastecode", new[] { "Colar código", "Paste code", "Pegar código" } },
            { "btn.exe", new[] { "Gerar EXE", "Make EXE", "Crear EXE" } },
            { "btn.load", new[] { "Carregar", "Load", "Cargar" } },
            { "btn.import", new[] { "Abrir arquivo", "Open file", "Abrir archivo" } },
            { "btn.delete", new[] { "Excluir", "Delete", "Eliminar" } },

            { "tip.rec", new[] { "Gravar / parar gravação (F8)", "Record / stop recording (F8)", "Grabar / detener grabación (F8)" } },
            { "tip.play", new[] { "Reproduzir / parar (F9)", "Play / stop (F9)", "Reproducir / detener (F9)" } },
            { "tip.save", new[] { "Salvar a macro em um arquivo .zdm", "Save the macro to a .zdm file", "Guardar la macro en un archivo .zdm" } },
            { "tip.copycode", new[] { "Copia um código de texto desta gravação. Quem colar no Zeta Task recebe a mesma gravação.",
                                      "Copies a text code of this recording. Anyone who pastes it in Zeta Task gets the same recording.",
                                      "Copia un código de texto de esta grabación. Quien lo pegue en Zeta Task recibe la misma grabación." } },
            { "tip.pastecode", new[] { "Importar uma gravação a partir de um código (Ctrl+V também funciona)",
                                       "Import a recording from a code (Ctrl+V works too)",
                                       "Importar una grabación desde un código (Ctrl+V también funciona)" } },
            { "tip.exe", new[] { "Criar um .exe que reproduz esta macro sozinho", "Create an .exe that plays this macro on its own", "Crear un .exe que reproduce esta macro solo" } },
            { "tip.load", new[] { "Carregar a macro selecionada (Enter ou duplo clique)", "Load the selected macro (Enter or double-click)", "Cargar la macro seleccionada (Enter o doble clic)" } },
            { "tip.import", new[] { "Abrir um .zdm de qualquer pasta", "Open a .zdm from any folder", "Abrir un .zdm de cualquier carpeta" } },
            { "tip.delete", new[] { "Mover para a Lixeira (Delete)", "Move to the Recycle Bin (Delete)", "Mover a la Papelera (Supr)" } },
            { "tip.folder", new[] { "Abrir a pasta da Biblioteca", "Open the Library folder", "Abrir la carpeta de la Biblioteca" } },
            { "tip.slider", new[] { "Use − e +, clique na barra, arraste ou use a roda do mouse", "Use − and +, click the bar, drag or use the mouse wheel", "Usa − y +, haz clic en la barra, arrastra o usa la rueda" } },

            { "sl.speed", new[] { "Velocidade", "Speed", "Velocidad" } },
            { "sl.repeat", new[] { "Repetir", "Repeat", "Repetir" } },
            { "sl.speed.s", new[] { "Vel.", "Speed", "Vel." } },
            { "sl.repeat.s", new[] { "Rep.", "Rep.", "Rep." } },

            { "tg.moves", new[] { "Gravar movimentos do mouse", "Record mouse movement", "Grabar movimiento del ratón" } },
            { "tg.moves.d", new[] { "Desligue para gravar só os cliques", "Turn off to record clicks only", "Desactívalo para grabar solo clics" } },
            { "tg.keys", new[] { "Gravar teclado", "Record keyboard", "Grabar teclado" } },
            { "tg.keys.d", new[] { "Teclas digitadas durante a gravação", "Keys typed while recording", "Teclas pulsadas durante la grabación" } },
            { "tg.count", new[] { "Contagem regressiva", "Countdown", "Cuenta regresiva" } },
            { "tg.count.d", new[] { "Espera 3 s antes de começar a gravar", "Waits 3 s before recording starts", "Espera 3 s antes de empezar a grabar" } },
            { "tg.skip", new[] { "Encurtar pausas longas", "Shorten long pauses", "Acortar pausas largas" } },
            { "tg.skip.d", new[] { "Pausas acima de 0,5 s viram 0,5 s", "Pauses over 0.5 s become 0.5 s", "Pausas de más de 0,5 s pasan a 0,5 s" } },
            { "tg.min", new[] { "Minimizar ao reproduzir", "Minimize while playing", "Minimizar al reproducir" } },
            { "tg.min.d", new[] { "Tira a janela da frente na reprodução", "Gets the window out of the way", "Quita la ventana de en medio" } },
            { "tg.auto", new[] { "Salvar gravações sozinho", "Auto-save recordings", "Guardar grabaciones solo" } },
            { "tg.auto.d", new[] { "Cada gravação vai para a Biblioteca", "Every recording goes to the Library", "Cada grabación va a la Biblioteca" } },
            { "tg.top", new[] { "Sempre visível", "Always on top", "Siempre visible" } },
            { "tg.top.d", new[] { "Fica acima das outras janelas", "Stays above other windows", "Queda encima de otras ventanas" } },
            { "tg.mini", new[] { "Abrir no modo compacto", "Start in compact mode", "Abrir en modo compacto" } },
            { "tg.mini.d", new[] { "Mostra só a barra mini ao iniciar", "Shows only the mini bar on start", "Muestra solo la barra mini al iniciar" } },
            { "lang.title", new[] { "Idioma", "Language", "Idioma" } },
            { "lang.desc", new[] { "Muda todos os textos do app", "Changes every text in the app", "Cambia todos los textos de la app" } },

            { "st.countdown", new[] { "A gravação começa em {0}…  (F8 cancela)", "Recording starts in {0}…  (F8 cancels)", "La grabación empieza en {0}…  (F8 cancela)" } },
            { "st.recording", new[] { "Gravando — aperte F8 para parar", "Recording — press F8 to stop", "Grabando — pulsa F8 para detener" } },
            { "st.playing", new[] { "Reproduzindo — aperte F9 para parar", "Playing — press F9 to stop", "Reproduciendo — pulsa F9 para detener" } },
            { "st.ready", new[] { "Pronto para reproduzir", "Ready to play", "Listo para reproducir" } },
            { "st.empty", new[] { "Pronto · aperte F8 ou Gravar para começar", "Ready · press F8 or Record to start", "Listo · pulsa F8 o Grabar para empezar" } },
            { "st.keys", new[] { "F8 gravar  ·  F9 reproduzir", "F8 record  ·  F9 play", "F8 grabar  ·  F9 reproducir" } },

            { "fl.hotkeys", new[] { "F8/F9 já estão em uso por outro programa — use os botões", "F8/F9 are used by another program — use the buttons", "F8/F9 ya los usa otro programa — usa los botones" } },
            { "fl.cancel", new[] { "Gravação cancelada", "Recording canceled", "Grabación cancelada" } },
            { "fl.recfail", new[] { "Falha ao iniciar a gravação", "Could not start recording", "No se pudo iniciar la grabación" } },
            { "fl.nothing", new[] { "Nada foi gravado", "Nothing was recorded", "No se grabó nada" } },
            { "fl.savedlib", new[] { "Gravação salva na Biblioteca", "Recording saved to the Library", "Grabación guardada en la Biblioteca" } },
            { "fl.savefail", new[] { "Gravado, mas não foi possível salvar: {0}", "Recorded, but could not save: {0}", "Grabado, pero no se pudo guardar: {0}" } },
            { "fl.recdone", new[] { "Gravação concluída", "Recording finished", "Grabación terminada" } },
            { "fl.needmacro", new[] { "Grave ou carregue uma macro primeiro", "Record or load a macro first", "Graba o carga una macro primero" } },
            { "fl.playdone", new[] { "Reprodução concluída", "Playback finished", "Reproducción terminada" } },
            { "fl.playstop", new[] { "Reprodução interrompida", "Playback stopped", "Reproducción detenida" } },
            { "fl.loaded", new[] { "Macro carregada", "Macro loaded", "Macro cargada" } },
            { "fl.openerr", new[] { "Erro ao abrir: {0}", "Could not open: {0}", "Error al abrir: {0}" } },
            { "fl.saved", new[] { "Macro salva", "Macro saved", "Macro guardada" } },
            { "fl.saveerr", new[] { "Erro ao salvar: {0}", "Could not save: {0}", "Error al guardar: {0}" } },
            { "fl.exe", new[] { "EXE criado: {0}", "EXE created: {0}", "EXE creado: {0}" } },
            { "fl.exeerr", new[] { "Erro ao gerar EXE: {0}", "Could not create EXE: {0}", "Error al crear EXE: {0}" } },
            { "fl.exename", new[] { "escolha um nome diferente do próprio Zeta Task", "pick a name other than Zeta Task itself", "elige un nombre distinto de Zeta Task" } },
            { "fl.trash", new[] { "Movida para a Lixeira", "Moved to the Recycle Bin", "Movida a la Papelera" } },
            { "fl.delerr", new[] { "Erro ao excluir: {0}", "Could not delete: {0}", "Error al eliminar: {0}" } },
            { "fl.codecopied", new[] { "Código copiado ({0} caracteres) — é só mandar", "Code copied ({0} characters) — just send it", "Código copiado ({0} caracteres) — solo envíalo" } },
            { "fl.codeimported", new[] { "Gravação importada do código", "Recording imported from code", "Grabación importada del código" } },
            { "fl.codebad", new[] { "Código inválido ou incompleto", "Invalid or incomplete code", "Código inválido o incompleto" } },
            { "err.notmacro", new[] { "Este arquivo não é uma macro do Zeta Task", "This file is not a Zeta Task macro", "Este archivo no es una macro de Zeta Task" } },

            { "dlg.filter", new[] { "Macro do Zeta Task (*.zdm)|*.zdm|Todos os arquivos (*.*)|*.*", "Zeta Task macro (*.zdm)|*.zdm|All files (*.*)|*.*", "Macro de Zeta Task (*.zdm)|*.zdm|Todos los archivos (*.*)|*.*" } },
            { "dlg.filtersave", new[] { "Macro do Zeta Task (*.zdm)|*.zdm", "Zeta Task macro (*.zdm)|*.zdm", "Macro de Zeta Task (*.zdm)|*.zdm" } },
            { "dlg.filterexe", new[] { "Programa (*.exe)|*.exe", "Program (*.exe)|*.exe", "Programa (*.exe)|*.exe" } },
            { "dlg.defname", new[] { "minha-macro", "my-macro", "mi-macro" } },
            { "dlg.delete", new[] { "Mover \"{0}\" para a Lixeira?", "Move \"{0}\" to the Recycle Bin?", "¿Mover \"{0}\" a la Papelera?" } },
            { "name.rec", new[] { "Gravação", "Recording", "Grabación" } },
            { "name.code", new[] { "Código", "Code", "Código" } },

            { "card.countdown", new[] { "Prepare-se — a gravação vai começar  ·  F8 cancela", "Get ready — recording is about to start  ·  F8 cancels", "Prepárate — la grabación va a empezar  ·  F8 cancela" } },
            { "card.recording", new[] { "Gravando  ·  {0} eventos", "Recording  ·  {0} events", "Grabando  ·  {0} eventos" } },
            { "card.recnote", new[] { "Os cliques na janela do Zeta Task não são gravados  ·  F8 para parar", "Clicks on the Zeta Task window are not recorded  ·  F8 to stop", "Los clics en la ventana de Zeta Task no se graban  ·  F8 para detener" } },
            { "card.empty", new[] { "Nenhuma macro carregada", "No macro loaded", "Ninguna macro cargada" } },
            { "card.empty1", new[] { "Aperte F8 (ou Gravar), faça as ações e aperte F8 de novo. Depois é só F9 para repetir.",
                                     "Press F8 (or Record), do your actions and press F8 again. Then just press F9 to repeat.",
                                     "Pulsa F8 (o Grabar), haz tus acciones y pulsa F8 de nuevo. Luego solo F9 para repetir." } },
            { "card.empty2", new[] { "Recebeu um código? Cole com Ctrl+V ou arraste um .zdm para esta janela.",
                                     "Got a code? Paste it with Ctrl+V, or drag a .zdm onto this window.",
                                     "¿Recibiste un código? Pégalo con Ctrl+V o arrastra un .zdm a esta ventana." } },
            { "card.current", new[] { "MACRO ATUAL", "CURRENT MACRO", "MACRO ACTUAL" } },
            { "card.unnamed", new[] { "Gravação sem nome", "Unnamed recording", "Grabación sin nombre" } },
            { "card.dur", new[] { "DURAÇÃO", "DURATION", "DURACIÓN" } },
            { "card.ev", new[] { "EVENTOS", "EVENTS", "EVENTOS" } },
            { "card.clicks", new[] { "CLIQUES", "CLICKS", "CLICS" } },
            { "card.keys", new[] { "TECLAS", "KEYS", "TECLAS" } },
            { "card.l.clicks", new[] { "cliques", "clicks", "clics" } },
            { "card.l.keys", new[] { "teclas", "keys", "teclas" } },
            { "card.l.moves", new[] { "movimento", "movement", "movimiento" } },
            { "card.round", new[] { "rodada {0} de {1}", "round {0} of {1}", "ronda {0} de {1}" } },

            { "lib.empty", new[] { "Sua biblioteca está vazia", "Your library is empty", "Tu biblioteca está vacía" } },
            { "lib.empty2", new[] { "Com \"Salvar gravações sozinho\" ligado, toda gravação aparece aqui.", "With \"Auto-save recordings\" on, every recording shows up here.", "Con \"Guardar grabaciones solo\" activado, cada grabación aparece aquí." } },
            { "lib.events", new[] { "{0} eventos", "{0} events", "{0} eventos" } },

            { "code.title", new[] { "Colar código de gravação", "Paste recording code", "Pegar código de grabación" } },
            { "code.hint", new[] { "Cole aqui o código que você recebeu (começa com ZT1-)", "Paste the code you received here (starts with ZT1-)", "Pega aquí el código que recibiste (empieza con ZT1-)" } },
            { "code.import", new[] { "Importar", "Import", "Importar" } },
            { "code.cancel", new[] { "Cancelar", "Cancel", "Cancelar" } },
        };
    }
}
