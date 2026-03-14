import { Component, OnInit, ViewEncapsulation } from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-falling-letters',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div class="falling-letters-container">
      @for (letter of letters; track letter.id) {
        <span 
          class="falling-letter"
          [style.left.%]="letter.left"
          [style.animation-delay]="letter.delay + 's'"
          [style.animation-duration]="letter.duration + 's'"
        >
          {{ letter.char }}
        </span>
      }
    </div>
  `,
  styles: [`
    .falling-letters-container {
      position: fixed;
      top: 0;
      left: 0;
      width: 100%;
      height: 100%;
      pointer-events: none;
      overflow: hidden;
      z-index: 0;
    }

    .falling-letter {
      position: absolute;
      top: -50px;
      color: white;
      font-size: 1.5rem;
      font-weight: 600;
      font-family: monospace;
      animation: fall linear infinite;
      user-select: none;
    }

    @keyframes fall {
      0% {
        transform: translateY(0) rotate(0deg);
        opacity: 0;
      }
      5% {
        opacity: 0.2;
      }
      50% {
        opacity: 0.2;
      }
      95% {
        opacity: 0.2;
      }
      100% {
        transform: translateY(100vh) rotate(360deg);
        opacity: 0;
      }
    }
  `],
  encapsulation: ViewEncapsulation.None // Добавьте это
})
export class FallingLettersComponent implements OnInit {
  letters: Array<{ id: number; char: string; left: number; delay: number; duration: number }> = [];

  ngOnInit() {
    const chars = '*&%$#@';
    const letterCount = 300; // Увеличьте количество

    for (let i = 0; i < letterCount; i++) {
      this.letters.push({
        id: i,
        char: chars[Math.floor(Math.random() * chars.length)],
        left: Math.random() * 100,
        delay: Math.random() * 5, // Увеличьте задержку
        duration: 4 + Math.random() * 3 // 4-9 секунд
      });
    }
  }
}