mergeInto(LibraryManager.library, {
    $TitanicSpeech: {
        session: null,
        state: 0,
        queue: [],
        retryTimer: null,
        retryCount: 0,
        watchingVisibility: false,
        checkedLocal: false,
        localLanguage: null,

        // Los códigos coinciden con Orden en TitanicVoz.cs.
        commands: {
            'avanza': 2, 'corre': 2,
            'alto': 3, 'para': 3, 'detente': 3,
            'salta': 4, 'saltar': 4,
            'interactua': 5, 'ayuda': 5,
            'dispara': 6, 'disparar': 6
        },

        parse: function (transcript) {
            var words = transcript.toLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g, '');
            var phrases = words.split(/[,.!?;¡¿]+/);
            var orders = [];
            for (var i = 0; i < phrases.length; i++) {
                var phrase = phrases[i].trim().replace(/\s+/g, ' ');
                var parsed = [];
                while (phrase) {
                    var movement = /^(?:(salta|saltar|corre|avanza|ve) )?(?:(?:a|hacia) )?(?:la )?(izquierda|derecha)(?= |$)/.exec(phrase);
                    var match = movement || /^(avanza|corre|alto|para|detente|salta|saltar|interactua|ayuda|dispara|disparar|y|e)(?= |$)/.exec(phrase);
                    if (!match) break;
                    if (movement) {
                        parsed.push(movement[2] === 'izquierda' ? 1 : 2);
                        if (movement[1] === 'salta' || movement[1] === 'saltar') parsed.push(4);
                    } else {
                        var order = TitanicSpeech.commands[match[1]];
                        if (order) parsed.push(order);
                    }
                    phrase = phrase.slice(match[0].length).trimStart();
                }
                if (!phrase) orders = orders.concat(parsed);
            }
            return orders;
        },

        enqueue: function (order) {
            if (TitanicSpeech.queue.length < 12) TitanicSpeech.queue.push(order);
        },

        stop: function (nextState) {
            var old = TitanicSpeech.session;
            TitanicSpeech.session = null;
            if (TitanicSpeech.retryTimer !== null) {
                clearTimeout(TitanicSpeech.retryTimer);
                TitanicSpeech.retryTimer = null;
            }
            TitanicSpeech.queue.length = 0;
            TitanicSpeech.state = nextState;
            if (old) {
                try { old.abort(); } catch (ignored) { }
            }
        },

        prepareLocal: function () {
            if (TitanicSpeech.checkedLocal) return;
            TitanicSpeech.checkedLocal = true;
            var Recognition = window.SpeechRecognition || window.webkitSpeechRecognition;
            if (!Recognition || typeof Recognition.available !== 'function') return;
            // El juego solo usa paquetes listos. La escucha normal no espera esta consulta.
            var available = function (lang) {
                return Promise.resolve().then(function () {
                    return Recognition.available({ langs: [lang], processLocally: true, quality: 'command' });
                }).then(function (state) { return state === 'available' ? lang : null; });
            };
            available('es-PE').then(function (lang) {
                return lang || available('es-ES');
            }).then(function (lang) {
                TitanicSpeech.localLanguage = lang;
            }).catch(function () {});
        },

        start: function () {
            if (TitanicSpeech.session || TitanicSpeech.retryTimer !== null) return;
            if (!TitanicSpeech.watchingVisibility) {
                TitanicSpeech.watchingVisibility = true;
                document.addEventListener('visibilitychange', function () {
                    if (document.hidden) TitanicSpeech.stop(0);
                });
            }
            TitanicSpeech.retryCount = 0;
            TitanicSpeech.prepareLocal();
            TitanicSpeech.listen();
        },

        retry: function (recognizer, healthy) {
            if (TitanicSpeech.session !== recognizer) return;
            if (document.hidden) { TitanicSpeech.stop(0); return; }
            if (healthy) TitanicSpeech.retryCount = 0;
            if (TitanicSpeech.retryCount >= 3) { TitanicSpeech.stop(6); return; }

            TitanicSpeech.session = null;
            TitanicSpeech.state = 8;
            var delay = 180 * Math.pow(2, TitanicSpeech.retryCount++);
            TitanicSpeech.retryTimer = setTimeout(function () {
                TitanicSpeech.retryTimer = null;
                TitanicSpeech.listen();
            }, delay);
        },

        listen: function () {
            if (document.hidden) { TitanicSpeech.stop(0); return; }
            var Recognition = window.SpeechRecognition || window.webkitSpeechRecognition;
            if (!Recognition) { TitanicSpeech.stop(3); return; }
            if (window.isSecureContext === false) { TitanicSpeech.stop(7); return; }

            try {
                var recognizer = new Recognition();
                var delivered = [];
                var started = 0;
                TitanicSpeech.session = recognizer;
                if (TitanicSpeech.state !== 8) TitanicSpeech.state = 1;
                var local = TitanicSpeech.localLanguage && 'processLocally' in recognizer;
                recognizer.lang = local ? TitanicSpeech.localLanguage : 'es-PE';
                if (local) recognizer.processLocally = true;
                recognizer.continuous = true;
                recognizer.interimResults = true;
                recognizer.maxAlternatives = 1;
                recognizer.onstart = function () {
                    if (TitanicSpeech.session !== recognizer) return;
                    started = Date.now();
                    TitanicSpeech.state = 2;
                };
                recognizer.onresult = function (event) {
                    if (TitanicSpeech.session !== recognizer || document.hidden) return;
                    TitanicSpeech.retryCount = 0;
                    delivered.length = event.results.length;
                    for (var i = event.resultIndex; i < event.results.length; i++) {
                        var result = event.results[i];
                        var orders = TitanicSpeech.parse(result[0].transcript);
                        var sent = delivered[i] || (delivered[i] = { direction: 0, jumped: false });
                        var direction = 0;
                        // Mantener solo la última dirección de una misma frase.
                        for (var j = 0; j < orders.length; j++) {
                            if (orders[j] <= 3) direction = orders[j];
                        }
                        if (direction && direction !== sent.direction) {
                            TitanicSpeech.enqueue(direction);
                            sent.direction = direction;
                        }
                        for (var j = 0; j < orders.length; j++) {
                            var order = orders[j];
                            if (order === 4 && !sent.jumped) {
                                TitanicSpeech.enqueue(order);
                                sent.jumped = true;
                            } else if (order >= 5 && result.isFinal) {
                                TitanicSpeech.enqueue(order);
                            }
                        }
                    }
                };
                recognizer.onerror = function (event) {
                    if (TitanicSpeech.session !== recognizer) return;
                    var code = event.error;
                    if (local && (code === 'language-not-supported' || code === 'service-not-allowed')) {
                        TitanicSpeech.localLanguage = null;
                        TitanicSpeech.retry(recognizer, true);
                        return;
                    }
                    if (code === 'no-speech' || code === 'network' || code === 'aborted') {
                        TitanicSpeech.retry(recognizer, code === 'no-speech' && started && Date.now() - started > 4000);
                        return;
                    }
                    var state = (code === 'not-allowed' || code === 'service-not-allowed') ? 4 :
                        code === 'audio-capture' ? 5 : 6;
                    TitanicSpeech.stop(state);
                };
                recognizer.onend = function () {
                    TitanicSpeech.retry(recognizer, started && Date.now() - started > 4000);
                };
                recognizer.start();
            } catch (error) {
                TitanicSpeech.stop(error.name === 'NotAllowedError' || error.name === 'SecurityError' ? 4 : 6);
            }
        }
    },

    TitanicVoiceStart__deps: ['$TitanicSpeech'],
    TitanicVoiceStart: function () { TitanicSpeech.start(); },
    TitanicVoiceStop__deps: ['$TitanicSpeech'],
    TitanicVoiceStop: function () { TitanicSpeech.stop(0); },
    TitanicVoiceStatus__deps: ['$TitanicSpeech'],
    TitanicVoiceStatus: function () {
        if (document.hidden && (TitanicSpeech.session || TitanicSpeech.retryTimer !== null)) TitanicSpeech.stop(0);
        if (!document.hidden) TitanicSpeech.prepareLocal();
        return TitanicSpeech.state;
    },
    TitanicVoiceRead__deps: ['$TitanicSpeech'],
    TitanicVoiceRead: function () { return TitanicSpeech.queue.length ? TitanicSpeech.queue.shift() : 0; },
    TitanicVoiceClear__deps: ['$TitanicSpeech'],
    TitanicVoiceClear: function () { TitanicSpeech.queue.length = 0; }
});
