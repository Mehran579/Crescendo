// Browser-side audio analysis for SongEqualizer (WebGL only).
        // Unity's GetSpectrumData returns zeros in WebGL, so this taps the browser's own audio:
        // every audio node Unity connects to the speakers is also routed into an AnalyserNode,
        // and the equalizer reads its frequency data each frame.
        var SongEqualizerWebGL = {
          $EQ: {
            analyser: null,
            data: null,
            ctx: null,
            wantedFft: 0,
        
            // Runs once when the page loads, before Unity creates any audio nodes.
            install: function () {
              if (typeof AudioNode === 'undefined' || AudioNode.prototype.__eqPatched) return;
              AudioNode.prototype.__eqPatched = true;
              var origConnect = AudioNode.prototype.connect;
              AudioNode.prototype.connect = function (dest) {
                var result = origConnect.apply(this, arguments);
                try {
                  if (dest && typeof AudioDestinationNode !== 'undefined' && dest instanceof AudioDestinationNode) {
                    var a = EQ.getAnalyser(this.context);
                    if (a && this !== a) origConnect.call(this, a); // listen only; analyser goes nowhere
                  }
                } catch (e) { }
                return result;
              };
            },
        
            getAnalyser: function (ctx) {
              if (!ctx) return null;
              if (EQ.ctx !== ctx || !EQ.analyser) {
                EQ.ctx = ctx;
                EQ.analyser = ctx.createAnalyser();
                EQ.analyser.fftSize = EQ.wantedFft || 2048;
                EQ.analyser.smoothingTimeConstant = 0; // SongEqualizer does its own smoothing
                EQ.data = new Float32Array(EQ.analyser.frequencyBinCount);
              }
              return EQ.analyser;
            }
          },
        
          // fftSize: power of two, 32..32768.
          EQ_Init: function (fftSize) {
            EQ.install();
            EQ.wantedFft = fftSize;
            return 1;
          },
        
          // Fills ptr (float[len]) with linear magnitudes, like Unity's GetSpectrumData.
          // Returns how many values were written (0 if no audio has played yet).
          EQ_GetSpectrum: function (ptr, len) {
            var a = EQ.analyser;
            if (!a) return 0;
            if (EQ.wantedFft && a.fftSize !== EQ.wantedFft) {
              try { a.fftSize = EQ.wantedFft; EQ.data = new Float32Array(a.frequencyBinCount); } catch (e) { }
            }
            a.getFloatFrequencyData(EQ.data);
            var n = Math.min(len, EQ.data.length);
            var base = ptr >> 2;
            for (var i = 0; i < n; i++) {
              var db = EQ.data[i];
              HEAPF32[base + i] = isFinite(db) ? Math.pow(10, db / 20) : 0;
            }
            return n;
          }
        };
        
        SongEqualizerWebGL.$EQ__postset = 'EQ.install();';
        autoAddDeps(SongEqualizerWebGL, '$EQ');
        mergeInto(LibraryManager.library, SongEqualizerWebGL);
        