import { DatePipe } from '@angular/common';
import { Component, OnDestroy, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { CardModule } from 'primeng/card';
import { MessageModule } from 'primeng/message';
import { ProgressSpinnerModule } from 'primeng/progressspinner';
import { RadioButtonModule } from 'primeng/radiobutton';
import { TagModule } from 'primeng/tag';

import {
  StudentExamDetail,
  StudentExamQuestion,
  StudentExamSession,
} from '../../../core/student/student.models';
import { StudentService } from '../../../core/student/student.service';

@Component({
  selector: 'app-student-exam-detail-page',
  imports: [
    DatePipe,
    FormsModule,
    ButtonModule,
    CardModule,
    MessageModule,
    ProgressSpinnerModule,
    RadioButtonModule,
    TagModule,
  ],
  templateUrl: './student-exam-detail.page.html',
  styleUrl: './student-exam-detail.page.css',
})
export class StudentExamDetailPage implements OnInit, OnDestroy {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly studentService = inject(StudentService);
  private timerId: ReturnType<typeof setInterval> | null = null;
  private autoSubmitStarted = false;
  private autoStartStarted = false;

  readonly examId = signal('');
  readonly detail = signal<StudentExamDetail | StudentExamSession | null>(null);
  readonly selectedAnswers = signal<Record<string, string>>({});
  readonly savedAnswers = signal<Record<string, string>>({});
  readonly savingQuestionId = signal<string | null>(null);
  readonly loading = signal(true);
  readonly starting = signal(false);
  readonly submitting = signal(false);
  readonly expired = signal(false);
  readonly remainingText = signal('--:--');
  readonly waitingSeconds = signal(0);
  readonly errorMessage = signal<string | null>(null);
  readonly successMessage = signal<string | null>(null);

  readonly answeredCount = computed(() => Object.keys(this.savedAnswers()).length);
  readonly totalQuestionCount = computed(() => {
    const detail = this.detail();
    return detail ? this.getTotalQuestionCount(detail) : 0;
  });

  ngOnInit(): void {
    const examId = this.route.snapshot.paramMap.get('examId');
    if (!examId) {
      this.errorMessage.set('Sınav bilgisi bulunamadı.');
      this.loading.set(false);
      return;
    }

    this.examId.set(examId);
    this.loadExam(examId);
  }

  ngOnDestroy(): void {
    this.stopTimer();
  }

  loadExam(examId: string): void {
    this.loading.set(true);
    this.errorMessage.set(null);

    this.studentService.getExam(examId).subscribe({
      next: (detail) => this.applyDetail(detail),
      error: (error) => {
        this.errorMessage.set(error?.error?.message ?? 'Sınav bilgisi yüklenemedi.');
        this.loading.set(false);
      },
      complete: () => this.loading.set(false),
    });
  }

  startExam(): void {
    if (this.starting()) {
      return;
    }

    const examId = this.examId();
    this.starting.set(true);
    this.errorMessage.set(null);
    this.successMessage.set(null);

    this.studentService.startExam(examId).subscribe({
      next: (session) => {
        this.applyDetail(session);
        this.successMessage.set('Sınav başlatıldı.');
      },
      error: (error) => {
        this.errorMessage.set(error?.error?.message ?? 'Sınav başlatılamadı. Lütfen birkaç saniye sonra tekrar deneyin.');
        this.starting.set(false);
      },
      complete: () => this.starting.set(false),
    });
  }

  selectAnswer(questionId: string, optionId: string): void {
    this.selectedAnswers.update((answers) => ({ ...answers, [questionId]: optionId }));
  }

  saveAnswer(question: StudentExamQuestion): void {
    const selectedOptionId = this.selectedAnswers()[question.questionId];
    if (!selectedOptionId || this.expired()) {
      return;
    }

    this.savingQuestionId.set(question.questionId);
    this.errorMessage.set(null);
    this.successMessage.set(null);

    this.studentService
      .saveAnswer(this.examId(), {
        questionId: question.questionId,
        selectedOptionId,
      })
      .subscribe({
        next: () => {
          this.savedAnswers.update((answers) => ({ ...answers, [question.questionId]: selectedOptionId }));
          this.successMessage.set('Cevap kaydedildi.');
        },
        error: (error) => {
          this.errorMessage.set(error?.error?.message ?? 'Cevap kaydedilemedi.');
          this.savingQuestionId.set(null);
        },
        complete: () => this.savingQuestionId.set(null),
      });
  }

  submitExam(): void {
    if (!window.confirm('Sınavı teslim etmek istediğinize emin misiniz?')) {
      return;
    }

    this.submit(false);
  }

  getStatusLabel(status: string): string {
    const labels: Record<string, string> = {
      NotStarted: 'Başlamadı',
      InProgress: 'Devam Ediyor',
      Submitted: 'Teslim Edildi',
      NotOpenYet: 'Henüz Başlamadı',
      WaitingRoomOpen: 'Bekleme Açık',
      Closed: 'Süresi Bitti',
    };

    return labels[status] ?? status;
  }

  private submit(isAutomatic: boolean): void {
    if (this.submitting()) {
      return;
    }

    this.submitting.set(true);
    this.errorMessage.set(null);
    this.successMessage.set(null);

    this.studentService.submitExam(this.examId()).subscribe({
      next: (result) => {
        if (isAutomatic) {
          this.successMessage.set('Sınav süreniz dolduğu için sınavınız otomatik teslim edildi.');
          setTimeout(() => this.router.navigateByUrl(`/student/results/${result.studentExamId}`), 1200);
          return;
        }

        this.router.navigateByUrl(`/student/results/${result.studentExamId}`);
      },
      error: (error) => {
        this.errorMessage.set(
          error?.error?.message ??
            (isAutomatic ? 'Süre bitti ancak sınav otomatik teslim edilemedi.' : 'Sınav teslim edilemedi.'),
        );
        this.submitting.set(false);
      },
      complete: () => this.submitting.set(false),
    });
  }

  private applyDetail(detail: StudentExamDetail | StudentExamSession): void {
    if (detail.status === 'Submitted' && detail.studentExamId) {
      this.router.navigateByUrl(`/student/results/${detail.studentExamId}`);
      return;
    }

    this.detail.set(detail);

    const answers = Object.fromEntries(
      detail.existingAnswers.map((answer) => [answer.questionId, answer.selectedOptionId]),
    );
    this.selectedAnswers.set(answers);
    this.savedAnswers.set(answers);

    if (detail.actualExpireAt) {
      this.startTimer(detail.actualExpireAt, detail.remainingSeconds);
    } else if (detail.canEnterWaitingRoom && detail.questions.length === 0) {
      this.startWaitingTimer(detail.startDate);
    } else {
      this.stopTimer();
    }
  }

  private startWaitingTimer(startDate: string): void {
    this.stopTimer();
    this.updateWaitingTime(startDate);
    this.timerId = setInterval(() => this.updateWaitingTime(startDate), 1000);
  }

  private updateWaitingTime(startDate: string): void {
    const remainingMs = new Date(startDate).getTime() - Date.now();
    const remainingSeconds = Math.max(0, Math.ceil(remainingMs / 1000));
    this.waitingSeconds.set(remainingSeconds);

    if (remainingSeconds <= 0 && !this.autoStartStarted) {
      this.autoStartStarted = true;
      this.stopTimer();
      this.startExam();
    }
  }

  private startTimer(actualExpireAt: string, initialRemainingSeconds: number): void {
    this.stopTimer();
    this.remainingText.set(this.formatRemainingTime(initialRemainingSeconds));
    this.expired.set(initialRemainingSeconds <= 0);
    this.updateRemainingTime(actualExpireAt);
    this.timerId = setInterval(() => this.updateRemainingTime(actualExpireAt), 1000);
  }

  private updateRemainingTime(actualExpireAt: string): void {
    const remainingMs = new Date(actualExpireAt).getTime() - Date.now();
    if (remainingMs <= 0) {
      this.remainingText.set('00:00');
      this.expired.set(true);
      this.stopTimer();
      if (!this.autoSubmitStarted) {
        this.autoSubmitStarted = true;
        this.submit(true);
      }
      return;
    }

    this.expired.set(false);
    const totalSeconds = Math.floor(remainingMs / 1000);
    this.remainingText.set(this.formatRemainingTime(totalSeconds));
  }

  private formatRemainingTime(totalSeconds: number): string {
    const minutes = Math.floor(totalSeconds / 60);
    const seconds = totalSeconds % 60;
    return `${minutes.toString().padStart(2, '0')}:${seconds.toString().padStart(2, '0')}`;
  }

  private stopTimer(): void {
    if (this.timerId) {
      clearInterval(this.timerId);
      this.timerId = null;
    }
  }

  private getTotalQuestionCount(detail: StudentExamDetail | StudentExamSession): number {
    return 'totalQuestionCount' in detail ? detail.totalQuestionCount : detail.questionCount;
  }
}
