import { Component, inject } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { DEMO_USERS, SessionService } from './core/session.service';

@Component({
  selector: 'app-root', standalone: true, imports: [RouterOutlet, RouterLink, RouterLinkActive],
  template: `
    <header>
      <strong>Claims</strong>
      @if (session.isStaff()) {
        <a routerLink="/staff/queue" routerLinkActive="active">Work queue</a>
        <a routerLink="/staff/dashboard" routerLinkActive="active">Dashboard</a>
      } @else {
        <a routerLink="/my-claims" routerLinkActive="active">My claims</a>
        <a routerLink="/new-claim" routerLinkActive="active">Report incident</a>
      }
      <span style="flex:1"></span>
      <select style="width:auto" [value]="session.user().id" (change)="switch($any($event.target).value)">
        @for (u of users; track u.id) { <option [value]="u.id">{{ u.name }}</option> }
      </select>
    </header>
    <main><router-outlet /></main>`,
})
export class AppComponent {
  session = inject(SessionService);
  router = inject(Router);
  users = DEMO_USERS;
  switch(id: string) {
    this.session.switchTo(id);
    this.router.navigateByUrl(this.session.isStaff() ? '/staff/queue' : '/my-claims');
  }
}
