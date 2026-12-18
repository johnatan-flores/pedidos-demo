import { Routes } from '@angular/router';
import { painelGuard } from './core/auth';

export const routes: Routes = [
  { path: '', loadComponent: () => import('./cardapio/cardapio.component').then(m => m.CardapioComponent), title: 'Alecrim & Brasa · Peça online' },
  { path: 'pedido/:codigo', loadComponent: () => import('./pedido/pedido.component').then(m => m.PedidoComponent), title: 'Seu pedido · Alecrim & Brasa' },
  { path: 'painel/login', loadComponent: () => import('./painel/login.component').then(m => m.LoginComponent), title: 'Entrar no painel · Alecrim & Brasa' },
  { path: 'painel', canActivate: [painelGuard], loadComponent: () => import('./painel/painel.component').then(m => m.PainelComponent), title: 'Painel da cozinha · Alecrim & Brasa' },
  { path: '**', redirectTo: '' },
];
