import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { CardModule } from 'primeng/card';
import { MessageModule } from 'primeng/message';
import { ProgressSpinnerModule } from 'primeng/progressspinner';
import { TableModule } from 'primeng/table';

import { TeacherResult } from '../../../core/teacher/teacher.models';
import { TeacherService } from '../../../core/teacher/teacher.service';

@Component({
  selector: 'app-teacher-results-page',
  imports: [DatePipe, ButtonModule, CardModule, MessageModule, ProgressSpinnerModule, TableModule],
  templateUrl: './teacher-results.page.html',
  styleUrl: './teacher-results.page.css',
})
export class TeacherResultsPage implements OnInit {
  private readonly router = inject(Router);
  private readonly teacherService = inject(TeacherService);

  readonly results = signal<TeacherResult[]>([]);
  readonly loading = signal(true);
  readonly errorMessage = signal<string | null>(null);

  ngOnInit(): void {
    this.loadResults();
  }

  loadResults(): void {
    this.loading.set(true);
    this.errorMessage.set(null);

    this.teacherService.getResults().subscribe({
      next: (results) => this.results.set(results),
      error: () => {
        this.errorMessage.set('Sınav sonuçları yüklenemedi.');
        this.loading.set(false);
      },
      complete: () => this.loading.set(false),
    });
  }

  openDetail(result: TeacherResult): void {
    this.router.navigateByUrl(`/teacher/results/${result.studentExamId}`);
  }
}
