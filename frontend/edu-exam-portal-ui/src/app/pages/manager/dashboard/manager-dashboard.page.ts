import { Component, OnInit, inject, signal } from '@angular/core';
import { CardModule } from 'primeng/card';
import { MessageModule } from 'primeng/message';
import { ProgressSpinnerModule } from 'primeng/progressspinner';

import { ManagerDashboard } from '../../../core/manager/manager.models';
import { ManagerService } from '../../../core/manager/manager.service';

@Component({
  selector: 'app-manager-dashboard-page',
  imports: [CardModule, MessageModule, ProgressSpinnerModule],
  templateUrl: './manager-dashboard.page.html',
  styleUrl: './manager-dashboard.page.css',
})
export class ManagerDashboardPage implements OnInit {
  private readonly managerService = inject(ManagerService);

  readonly loading = signal(true);
  readonly errorMessage = signal<string | null>(null);
  readonly dashboard = signal<ManagerDashboard | null>(null);

  ngOnInit(): void {
    this.loadDashboard();
  }

  loadDashboard(): void {
    this.loading.set(true);
    this.errorMessage.set(null);

    this.managerService.getDashboard().subscribe({
      next: (dashboard) => this.dashboard.set(dashboard),
      error: () => {
        this.errorMessage.set('Panel bilgileri yüklenemedi.');
        this.loading.set(false);
      },
      complete: () => this.loading.set(false),
    });
  }
}
