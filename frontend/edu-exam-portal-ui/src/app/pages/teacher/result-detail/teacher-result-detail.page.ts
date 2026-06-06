import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { CardModule } from 'primeng/card';
import { MessageModule } from 'primeng/message';
import { ProgressSpinnerModule } from 'primeng/progressspinner';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';

import { TeacherResultDetail } from '../../../core/teacher/teacher.models';
import { TeacherService } from '../../../core/teacher/teacher.service';

@Component({
  selector: 'app-teacher-result-detail-page',
  imports: [DatePipe, CardModule, MessageModule, ProgressSpinnerModule, TableModule, TagModule],
  templateUrl: './teacher-result-detail.page.html',
  styleUrl: './teacher-result-detail.page.css',
})
export class TeacherResultDetailPage implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly teacherService = inject(TeacherService);

  readonly result = signal<TeacherResultDetail | null>(null);
  readonly loading = signal(true);
  readonly errorMessage = signal<string | null>(null);

  ngOnInit(): void {
    const studentExamId = this.route.snapshot.paramMap.get('studentExamId');
    if (!studentExamId) {
      this.errorMessage.set('Sonuç bilgisi bulunamadı.');
      this.loading.set(false);
      return;
    }

    this.teacherService.getResultDetail(studentExamId).subscribe({
      next: (result) => this.result.set(result),
      error: (error) => {
        this.errorMessage.set(error?.error?.message ?? 'Sonuç detayı yüklenemedi.');
        this.loading.set(false);
      },
      complete: () => this.loading.set(false),
    });
  }

  getStatusLabel(question: { isCorrect: boolean; isBlank: boolean }): string {
    if (question.isBlank) {
      return 'Boş';
    }

    return question.isCorrect ? 'Doğru' : 'Yanlış';
  }

  getStatusSeverity(question: { isCorrect: boolean; isBlank: boolean }): 'success' | 'danger' | 'secondary' {
    if (question.isBlank) {
      return 'secondary';
    }

    return question.isCorrect ? 'success' : 'danger';
  }
}
