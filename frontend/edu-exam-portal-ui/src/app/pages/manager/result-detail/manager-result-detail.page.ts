import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { CardModule } from 'primeng/card';
import { MessageModule } from 'primeng/message';
import { ProgressSpinnerModule } from 'primeng/progressspinner';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';

import { ManagerResultDetail } from '../../../core/manager/manager.models';
import { ManagerService } from '../../../core/manager/manager.service';

@Component({
  selector: 'app-manager-result-detail-page',
  imports: [DatePipe, CardModule, MessageModule, ProgressSpinnerModule, TableModule, TagModule],
  templateUrl: './manager-result-detail.page.html',
  styleUrl: './manager-result-detail.page.css',
})
export class ManagerResultDetailPage implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly managerService = inject(ManagerService);

  readonly result = signal<ManagerResultDetail | null>(null);
  readonly loading = signal(true);
  readonly errorMessage = signal<string | null>(null);

  ngOnInit(): void {
    const studentExamId = this.route.snapshot.paramMap.get('studentExamId');
    if (!studentExamId) {
      this.errorMessage.set('Sonuç bilgisi bulunamadı.');
      this.loading.set(false);
      return;
    }

    this.managerService.getResultDetail(studentExamId).subscribe({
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
