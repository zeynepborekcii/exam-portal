import { Component, OnInit, inject, signal } from '@angular/core';
import { CardModule } from 'primeng/card';
import { MessageModule } from 'primeng/message';
import { ProgressSpinnerModule } from 'primeng/progressspinner';

import { StudentDashboard } from '../../../core/student/student.models';
import { StudentService } from '../../../core/student/student.service';

@Component({
  selector: 'app-student-dashboard-page',
  imports: [CardModule, MessageModule, ProgressSpinnerModule],
  templateUrl: './student-dashboard.page.html',
  styleUrl: './student-dashboard.page.css',
})
export class StudentDashboardPage implements OnInit {
  private readonly studentService = inject(StudentService);

  readonly dashboard = signal<StudentDashboard | null>(null);
  readonly loading = signal(true);
  readonly errorMessage = signal<string | null>(null);

  ngOnInit(): void {
    this.loadDashboard();
  }

  loadDashboard(): void {
    this.loading.set(true);
    this.errorMessage.set(null);

    this.studentService.getDashboard().subscribe({
      next: (dashboard) => this.dashboard.set(dashboard),
      error: () => {
        this.errorMessage.set('Öğrenci paneli yüklenemedi.');
        this.loading.set(false);
      },
      complete: () => this.loading.set(false),
    });
  }
}
