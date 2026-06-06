import { Component, OnInit, inject, signal } from '@angular/core';
import { CardModule } from 'primeng/card';
import { MessageModule } from 'primeng/message';
import { ProgressSpinnerModule } from 'primeng/progressspinner';

import { TeacherDashboard } from '../../../core/teacher/teacher.models';
import { TeacherService } from '../../../core/teacher/teacher.service';

@Component({
  selector: 'app-teacher-dashboard-page',
  imports: [CardModule, MessageModule, ProgressSpinnerModule],
  templateUrl: './teacher-dashboard.page.html',
  styleUrl: './teacher-dashboard.page.css',
})
export class TeacherDashboardPage implements OnInit {
  private readonly teacherService = inject(TeacherService);

  readonly loading = signal(true);
  readonly errorMessage = signal<string | null>(null);
  readonly dashboard = signal<TeacherDashboard | null>(null);

  ngOnInit(): void {
    this.loadDashboard();
  }

  loadDashboard(): void {
    this.loading.set(true);
    this.errorMessage.set(null);

    this.teacherService.getDashboard().subscribe({
      next: (dashboard) => this.dashboard.set(dashboard),
      error: () => {
        this.errorMessage.set('Panel bilgileri yüklenemedi.');
        this.loading.set(false);
      },
      complete: () => this.loading.set(false),
    });
  }
}
