import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import {
  SaveStudentAnswerRequest,
  StudentAnswerResponse,
  StudentCourse,
  StudentDashboard,
  StudentExam,
  StudentExamDetail,
  StudentExamSession,
  StudentResult,
  StudentResultDetail,
} from './student.models';

@Injectable({ providedIn: 'root' })
export class StudentService {
  constructor(private readonly http: HttpClient) {}

  getDashboard(): Observable<StudentDashboard> {
    return this.http.get<StudentDashboard>('/api/student/dashboard');
  }

  getCourses(): Observable<StudentCourse[]> {
    return this.http.get<StudentCourse[]>('/api/student/courses');
  }

  getExams(): Observable<StudentExam[]> {
    return this.http.get<StudentExam[]>('/api/student/exams');
  }

  getExam(examId: string): Observable<StudentExamDetail | StudentExamSession> {
    return this.http.get<StudentExamDetail | StudentExamSession>(`/api/student/exams/${examId}`);
  }

  startExam(examId: string): Observable<StudentExamSession> {
    return this.http.post<StudentExamSession>(`/api/student/exams/${examId}/start`, {});
  }

  saveAnswer(examId: string, request: SaveStudentAnswerRequest): Observable<StudentAnswerResponse> {
    return this.http.post<StudentAnswerResponse>(`/api/student/exams/${examId}/answer`, request);
  }

  submitExam(examId: string): Observable<StudentResult> {
    return this.http.post<StudentResult>(`/api/student/exams/${examId}/submit`, {});
  }

  getResults(): Observable<StudentResult[]> {
    return this.http.get<StudentResult[]>('/api/student/results');
  }

  getResultDetail(studentExamId: string): Observable<StudentResultDetail> {
    return this.http.get<StudentResultDetail>(`/api/student/results/${studentExamId}`);
  }
}
