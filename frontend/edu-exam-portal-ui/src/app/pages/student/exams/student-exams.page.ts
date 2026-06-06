import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { CardModule } from 'primeng/card';
import { MessageModule } from 'primeng/message';
import { ProgressSpinnerModule } from 'primeng/progressspinner';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';

import { StudentExam, StudentExamStatus } from '../../../core/student/student.models';
import { StudentService } from '../../../core/student/student.service';

@Component({
  selector: 'app-student-exams-page',
  imports: [DatePipe, ButtonModule, CardModule, MessageModule, ProgressSpinnerModule, TableModule, TagModule],
  templateUrl: './student-exams.page.html',
  styleUrl: './student-exams.page.css',
})
export class StudentExamsPage implements OnInit {
  private readonly studentService = inject(StudentService);
  private readonly router = inject(Router);

  readonly exams = signal<StudentExam[]>([]);
  readonly loading = signal(true);
  readonly errorMessage = signal<string | null>(null);

  ngOnInit(): void {
    this.loadExams();
  }

  loadExams(): void {
    this.loading.set(true);
    this.errorMessage.set(null);

    this.studentService.getExams().subscribe({
      next: (exams) => this.exams.set(exams),
      error: () => {
        this.errorMessage.set('Sınavlarınız yüklenemedi.');
        this.loading.set(false);
      },
      complete: () => this.loading.set(false),
    });
  }

  openExam(exam: StudentExam): void {
    this.router.navigateByUrl(`/student/exams/${exam.id}`);
  }

  openResult(exam: StudentExam): void {
    if (exam.studentExamId) {
      this.router.navigateByUrl(`/student/results/${exam.studentExamId}`);
    }
  }

  getStatusLabel(status: StudentExamStatus): string {
    const labels: Record<StudentExamStatus, string> = {
      NotStarted: 'Başlamadı',
      InProgress: 'Devam Ediyor',
      Submitted: 'Teslim Edildi',
      NotOpenYet: 'Henüz Başlamadı',
      WaitingRoomOpen: 'Bekleme Açık',
      Closed: 'Süresi Bitti',
    };

    return labels[status];
  }

  getStatusSeverity(status: StudentExamStatus): 'success' | 'info' | 'warn' | 'danger' | 'secondary' {
    if (status === 'Submitted') {
      return 'success';
    }

    if (status === 'InProgress') {
      return 'info';
    }

    if (status === 'NotStarted' || status === 'WaitingRoomOpen') {
      return 'warn';
    }

    if (status === 'Closed') {
      return 'danger';
    }

    return 'secondary';
  }
}
