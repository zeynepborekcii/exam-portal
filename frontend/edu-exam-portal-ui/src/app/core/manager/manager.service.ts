import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import {
  Course,
  CourseAssignmentUser,
  AssignUserToCourseRequest,
  CreateCourseRequest,
  CreateManagerUserRequest,
  ManagerDashboard,
  ManagerResult,
  ManagerResultDetail,
  ManagerUser,
} from './manager.models';

@Injectable({ providedIn: 'root' })
export class ManagerService {
  constructor(private readonly http: HttpClient) {}

  getDashboard(): Observable<ManagerDashboard> {
    return this.http.get<ManagerDashboard>('/api/manager/dashboard');
  }

  getTeachers(): Observable<ManagerUser[]> {
    return this.http.get<ManagerUser[]>('/api/manager/teachers');
  }

  createTeacher(request: CreateManagerUserRequest): Observable<ManagerUser> {
    return this.http.post<ManagerUser>('/api/manager/teachers', request);
  }

  getStudents(): Observable<ManagerUser[]> {
    return this.http.get<ManagerUser[]>('/api/manager/students');
  }

  createStudent(request: CreateManagerUserRequest): Observable<ManagerUser> {
    return this.http.post<ManagerUser>('/api/manager/students', request);
  }

  getCourses(): Observable<Course[]> {
    return this.http.get<Course[]>('/api/manager/courses');
  }

  createCourse(request: CreateCourseRequest): Observable<Course> {
    return this.http.post<Course>('/api/manager/courses', request);
  }

  assignTeacher(courseId: string, request: AssignUserToCourseRequest): Observable<CourseAssignmentUser> {
    return this.http.post<CourseAssignmentUser>(`/api/manager/courses/${courseId}/assign-teacher`, request);
  }

  assignStudent(courseId: string, request: AssignUserToCourseRequest): Observable<CourseAssignmentUser> {
    return this.http.post<CourseAssignmentUser>(`/api/manager/courses/${courseId}/assign-student`, request);
  }

  getCourseTeachers(courseId: string): Observable<CourseAssignmentUser[]> {
    return this.http.get<CourseAssignmentUser[]>(`/api/manager/courses/${courseId}/teachers`);
  }

  getCourseStudents(courseId: string): Observable<CourseAssignmentUser[]> {
    return this.http.get<CourseAssignmentUser[]>(`/api/manager/courses/${courseId}/students`);
  }

  getResults(): Observable<ManagerResult[]> {
    return this.http.get<ManagerResult[]>('/api/manager/results');
  }

  getResultDetail(studentExamId: string): Observable<ManagerResultDetail> {
    return this.http.get<ManagerResultDetail>(`/api/manager/results/${studentExamId}`);
  }
}
