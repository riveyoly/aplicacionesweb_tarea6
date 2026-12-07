import { Routes } from '@angular/router';
import { authGuard, invitadoGuard, rolGuard } from './core/guards/auth.guards';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'inicio' },
  {
    path: 'login',
    title: 'Iniciar sesión',
    canActivate: [invitadoGuard],
    loadComponent: () => import('./features/login/login').then((m) => m.Login),
  },
  {
    path: 'inicio',
    title: 'Inicio',
    canActivate: [authGuard],
    loadComponent: () => import('./features/inicio/inicio').then((m) => m.Inicio),
  },
  {
    path: 'clientes',
    canActivate: [authGuard],
    children: [
      {
        path: '',
        title: 'Clientes',
        loadComponent: () =>
          import('./features/clientes/lista/clientes-lista').then((m) => m.ClientesLista),
      },
      {
        path: 'nuevo',
        title: 'Nuevo cliente',
        canActivate: [rolGuard],
        data: { rol: 'Administrador' },
        loadComponent: () =>
          import('./features/clientes/nuevo/cliente-nuevo').then((m) => m.ClienteNuevo),
      },
    ],
  },
  {
    path: '**',
    title: 'Página no encontrada',
    loadComponent: () =>
      import('./features/no-encontrado/no-encontrado').then((m) => m.NoEncontrado),
  },
];
