import { Injectable, signal } from '@angular/core';

/**
 * Anuncio por voz de las pantallas de sala (RF-04). Usa `speechSynthesis` del
 * navegador con el texto (`ttsText`), la voz y el volumen que ya vienen en el
 * evento SignalR. Silenciable: la pantalla puede estar en un pasillo sin altavoz.
 */
@Injectable({ providedIn: 'root' })
export class AnnouncerService {
  readonly enabled = signal(true);
  readonly supported = typeof window !== 'undefined' && 'speechSynthesis' in window;

  private voices: SpeechSynthesisVoice[] = [];

  constructor() {
    if (this.supported) {
      const load = () => (this.voices = window.speechSynthesis.getVoices());
      load();
      window.speechSynthesis.onvoiceschanged = load;
    }
  }

  toggle(): void {
    this.enabled.update((v) => !v);
    if (!this.enabled() && this.supported) window.speechSynthesis.cancel();
  }

  /** `voiceHint` es un nombre como "es-ES-Standard-A"; se resuelve al voz
   *  disponible cuyo `lang` empiece igual, o a la primera voz española. */
  announce(text: string, voiceHint = '', volume = 80): void {
    if (!this.supported || !this.enabled() || !text) return;

    const u = new SpeechSynthesisUtterance(text);
    u.volume = Math.min(1, Math.max(0, volume / 100));
    u.rate = 0.95;
    u.pitch = 1;

    const lang = voiceHint.slice(0, 5).toLowerCase();
    const match =
      this.voices.find((v) => v.lang.toLowerCase().startsWith(lang && lang.includes('-') ? lang : 'es')) ??
      this.voices.find((v) => v.lang.toLowerCase().startsWith('es'));
    if (match) {
      u.voice = match;
      u.lang = match.lang;
    } else {
      u.lang = 'es-ES';
    }

    window.speechSynthesis.cancel();
    window.speechSynthesis.speak(u);
  }
}
