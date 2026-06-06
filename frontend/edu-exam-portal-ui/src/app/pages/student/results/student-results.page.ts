import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { CardModule } from 'primeng/card';
import { MessageModule } from 'primeng/message';
import { ProgressSpinnerModule } from 'primeng/progressspinner';
import { TableModule } from 'primeng/table';

import { StudentResult } from '../../../core/student/student.models';
import { StudentService } from '../../../core/student/student.service';

@Component({
  selector: 'app-student-results-page',
  imports: [DatePipe, ButtonModule, CardModule, MessageModule, ProgressSpinnerModule, TableModule],
  templateUrl: './student-results.page.html',
  styleUrl: './student-results.page.css',
})
export class StudentResultsPage implements OnInit {
  private readonly router = inject(Router);
  private readonly studentService = inject(StudentService);

  readonly results = signal<StudentResult[]>([]);
  readonly loading = signal(true);
  readonly errorMessage = signal<string | null>(null);

  ngOnInit(): void {
    this.loadResults();
  }

  loadResults(): void {
    this.loading.set(true);
    this.errorMessage.set(null);

    this.studentService.getResults().subscribe({
      next: (results) => this.results.set(results),
      error: () => {
        this.errorMessage.set('Sonuçlarınız yüklenemedi.');
        this.loading.set(false);
      },
      complete: () => this.loading.set(false),
    });
  }

  openDetail(result: StudentResult): void {
    this.router.navigateByUrl(`/student/results/${result.studentExamId}`);
  }
}
