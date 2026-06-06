import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { CardModule } from 'primeng/card';
import { MessageModule } from 'primeng/message';
import { ProgressSpinnerModule } from 'primeng/progressspinner';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';

import { StudentResultDetail, StudentResultQuestionStatus } from '../../../core/student/student.models';
import { StudentService } from '../../../core/student/student.service';

@Component({
  selector: 'app-student-result-detail-page',
  imports: [DatePipe, CardModule, MessageModule, ProgressSpinnerModule, TableModule, TagModule],
  templateUrl: './student-result-detail.page.html',
  styleUrl: './student-result-detail.page.css',
})
export class StudentResultDetailPage implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly studentService = inject(StudentService);

  readonly result = signal<StudentResultDetail | null>(null);
  readonly loading = signal(true);
  readonly errorMessage = signal<string | null>(null);

  ngOnInit(): void {
    const studentExamId = this.route.snapshot.paramMap.get('studentExamId');
    if (!studentExamId) {
      this.errorMessage.set('Sonuç bilgisi bulunamadı.');
      this.loading.set(false);
      return;
    }

    this.loadResult(studentExamId);
  }

  loadResult(studentExamId: string): void {
    this.loading.set(true);
    this.errorMessage.set(null);

    this.studentService.getResultDetail(studentExamId).subscribe({
      next: (result) => this.result.set(result),
      error: (error) => {
        this.errorMessage.set(error?.error?.message ?? 'Sonuç detayı yüklenemedi.');
        this.loading.set(false);
      },
      complete: () => this.loading.set(false),
    });
  }

  getStatusLabel(status: StudentResultQuestionStatus): string {
    if (status === 'Correct') {
      return 'Doğru';
    }

    if (status === 'Wrong') {
      return 'Yanlış';
    }

    return 'Boş';
  }

  getStatusSeverity(status: StudentResultQuestionStatus): 'success' | 'danger' | 'secondary' {
    if (status === 'Correct') {
      return 'success';
    }

    if (status === 'Wrong') {
      return 'danger';
    }

    return 'secondary';
  }
}
