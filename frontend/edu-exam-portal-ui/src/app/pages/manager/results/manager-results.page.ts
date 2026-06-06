import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { CardModule } from 'primeng/card';
import { MessageModule } from 'primeng/message';
import { ProgressSpinnerModule } from 'primeng/progressspinner';
import { TableModule } from 'primeng/table';

import { ManagerResult } from '../../../core/manager/manager.models';
import { ManagerService } from '../../../core/manager/manager.service';

@Component({
  selector: 'app-manager-results-page',
  imports: [DatePipe, ButtonModule, CardModule, MessageModule, ProgressSpinnerModule, TableModule],
  templateUrl: './manager-results.page.html',
  styleUrl: './manager-results.page.css',
})
export class ManagerResultsPage implements OnInit {
  private readonly router = inject(Router);
  private readonly managerService = inject(ManagerService);

  readonly results = signal<ManagerResult[]>([]);
  readonly loading = signal(true);
  readonly errorMessage = signal<string | null>(null);

  ngOnInit(): void {
    this.loadResults();
  }

  loadResults(): void {
    this.loading.set(true);
    this.errorMessage.set(null);

    this.managerService.getResults().subscribe({
      next: (results) => this.results.set(results),
      error: () => {
        this.errorMessage.set('Sınav sonuçları yüklenemedi.');
        this.loading.set(false);
      },
      complete: () => this.loading.set(false),
    });
  }

  openDetail(result: ManagerResult): void {
    this.router.navigateByUrl(`/manager/results/${result.studentExamId}`);
  }
}
