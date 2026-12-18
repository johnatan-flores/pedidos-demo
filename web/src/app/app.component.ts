import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet],
  template: `
    <div class="demo-faixa" role="note">
      Site de demonstração criado pela <a href="https://johnatanflores.com.br/jf-studio/" target="_blank" rel="noopener">JF Studio</a> · restaurante e pedidos fictícios, nada é cobrado
    </div>
    <router-outlet />
  `,
})
export class AppComponent {}
