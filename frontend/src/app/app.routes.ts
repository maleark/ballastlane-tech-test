import { Routes } from '@angular/router';
import { authGuard } from './guards/auth.guard';
import { Login } from './pages/login/login';
import { Inventory } from './pages/inventory/inventory';

export const routes: Routes = [
  { path: 'login', component: Login },
  { path: 'inventory', component: Inventory, canActivate: [authGuard] },
  { path: '', redirectTo: 'inventory', pathMatch: 'full' },
  { path: '**', redirectTo: 'inventory' },
];
