import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { ButtonModule } from 'primeng/button';
import { CardModule } from 'primeng/card';
import { DialogModule } from 'primeng/dialog';
import { MessageModule } from 'primeng/message';
import { ProgressSpinnerModule } from 'primeng/progressspinner';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';

import { TeacherExamDetail, TeacherExamList } from '../../../core/teacher/teacher.models';
import { TeacherService } from '../../../core/teacher/teacher.service';

@Component({
  selector: 'app-teacher-exams-page',
  imports: [
    DatePipe,
    ButtonModule,
    CardModule,
    DialogModule,
    MessageModule,
    ProgressSpinnerModule,
    TableModule,
    TagModule,
  ],
  templateUrl: './teacher-exams.page.html',
  styleUrl: './teacher-exams.page.css',
})
export class TeacherExamsPage implements OnInit {
  private readonly teacherService = inject(TeacherService);

  readonly exams = signal<TeacherExamList[]>([]);
  readonly selectedExam = signal<TeacherExamDetail | null>(null);
  readonly detailDialogVisible = signal(false);
  readonly loading = signal(true);
  readonly detailLoading = signal(false);
  readonly detailExamId = signal<string | null>(null);
  readonly detailErrorMessage = signal<string | null>(null);
  readonly actionExamId = signal<string | null>(null);
  readonly pdfDownloadExamId = signal<string | null>(null);
  readonly errorMessage = signal<string | null>(null);
  readonly successMessage = signal<string | null>(null);

  ngOnInit(): void {
    this.loadExams();
  }

  loadExams(): void {
    this.loading.set(true);
    this.errorMessage.set(null);

    this.teacherService.getExams().subscribe({
      next: (exams) => this.exams.set(exams),
      error: () => {
        this.errorMessage.set('Sınavlarınız yüklenemedi.');
        this.loading.set(false);
      },
      complete: () => this.loading.set(false),
    });
  }

  showDetail(examId: string): void {
    this.selectedExam.set(null);
    this.detailDialogVisible.set(true);
    this.detailLoading.set(true);
    this.detailExamId.set(examId);
    this.detailErrorMessage.set(null);
    this.errorMessage.set(null);
    this.successMessage.set(null);

    this.teacherService.getExamDetail(examId).subscribe({
      next: (exam) => this.selectedExam.set({ ...exam, questions: exam.questions ?? [] }),
      error: (error) => {
        this.detailErrorMessage.set(error?.error?.message ?? 'Sınav detayı yüklenemedi.');
        this.detailLoading.set(false);
        this.detailExamId.set(null);
      },
      complete: () => {
        this.detailLoading.set(false);
        this.detailExamId.set(null);
      },
    });
  }

  closeDetailDialog(): void {
    this.detailDialogVisible.set(false);
    this.detailLoading.set(false);
    this.detailExamId.set(null);
    this.detailErrorMessage.set(null);
  }

  downloadPdf(exam: TeacherExamList): void {
    this.pdfDownloadExamId.set(exam.id);
    this.errorMessage.set(null);
    this.successMessage.set(null);

    this.teacherService.downloadExamPdf(exam.id).subscribe({
      next: (blob) => {
        const url = URL.createObjectURL(blob);
        const link = document.createElement('a');
        link.href = url;
        link.download = `sinav-${this.toSafeFileName(exam.title)}.pdf`;
        link.click();
        URL.revokeObjectURL(url);
      },
      error: () => {
        this.errorMessage.set('PDF indirilemedi.');
        this.pdfDownloadExamId.set(null);
      },
      complete: () => this.pdfDownloadExamId.set(null),
    });
  }

  publishExam(exam: TeacherExamList): void {
    this.updatePublication(exam.id, true);
  }

  unpublishExam(exam: TeacherExamList): void {
    this.updatePublication(exam.id, false);
  }

  getDifficultySeverity(difficulty: string): 'success' | 'info' | 'warn' | 'danger' | 'secondary' {
    if (difficulty === 'Easy') {
      return 'success';
    }

    if (difficulty === 'Medium') {
      return 'info';
    }

    if (difficulty === 'Hard') {
      return 'danger';
    }

    return 'secondary';
  }

  private updatePublication(examId: string, publish: boolean): void {
    this.actionExamId.set(examId);
    this.errorMessage.set(null);
    this.successMessage.set(null);

    const request = publish
      ? this.teacherService.publishExam(examId)
      : this.teacherService.unpublishExam(examId);

    request.subscribe({
      next: () => {
        this.successMessage.set(publish ? 'Sınav yayınlandı.' : 'Sınav yayından kaldırıldı.');
        this.loadExams();

        if (this.selectedExam()?.id === examId) {
          this.showDetail(examId);
        }
      },
      error: (error) => {
        this.errorMessage.set(this.getPublicationErrorMessage(error, publish));
        this.actionExamId.set(null);
      },
      complete: () => this.actionExamId.set(null),
    });
  }

  private getPublicationErrorMessage(error: unknown, publish: boolean): string {
    const message = (error as { error?: { message?: string } })?.error?.message;
    if (publish && message?.includes('çakışıyor')) {
      return 'Sınav yayınlanamadı. Bu sınav, aynı öğrenciye ait başka bir sınavla saat aralığında çakışıyor.';
    }

    return message ?? 'Sınav durumu güncellenemedi.';
  }

  private toSafeFileName(title: string): string {
    const fileName = title
      .trim()
      .toLocaleLowerCase('tr-TR')
      .normalize('NFD')
      .replace(/[\u0300-\u036f]/g, '')
      .replace(/ı/g, 'i')
      .replace(/[^a-z0-9]+/g, '-')
      .replace(/^-+|-+$/g, '');

    return fileName || 'sinav';
  }
}
