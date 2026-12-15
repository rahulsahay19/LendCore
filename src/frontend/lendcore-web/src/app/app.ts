import { Component, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { IdentityService } from './core/identity.service';

@Component({
  imports: [RouterLink, RouterLinkActive, RouterOutlet],
  selector: 'app-root',
  styleUrl: './app.scss',
  templateUrl: './app.html',
})
export class App {
  protected readonly identity = inject(IdentityService);
  protected switchTenant(event: Event): void {
    this.identity.switchTenant((event.target as HTMLSelectElement).value);
  }
}
