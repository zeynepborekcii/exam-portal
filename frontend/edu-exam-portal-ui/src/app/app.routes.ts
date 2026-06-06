import { Routes } from '@angular/router';

import { authGuard } from './core/auth/auth.guard';
import { roleGuard } from './core/auth/role.guard';
import { MainLayoutComponent } from './layout/main-layout/main-layout.component';
import { LoginPage } from './pages/login/login.page';
import { ManagerCourseAssignmentsPage } from './pages/manager/course-assignments/manager-course-assignments.page';
import { ManagerCoursesPage } from './pages/manager/courses/manager-courses.page';
import { ManagerDashboardPage } from './pages/manager/dashboard/manager-dashboard.page';
import { ManagerResultDetailPage } from './pages/manager/result-detail/manager-result-detail.page';
import { ManagerResultsPage } from './pages/manager/results/manager-results.page';
import { ManagerUsersPage } from './pages/manager/users/manager-users.page';
import { PlaceholderPage } from './pages/placeholder/placeholder.page';
import { StudentCoursesPage } from './pages/student/courses/student-courses.page';
import { StudentDashboardPage } from './pages/student/dashboard/student-dashboard.page';
import { StudentExamDetailPage } from './pages/student/exam-detail/student-exam-detail.page';
import { StudentExamsPage } from './pages/student/exams/student-exams.page';
import { StudentResultDetailPage } from './pages/student/result-detail/student-result-detail.page';
import { StudentResultsPage } from './pages/student/results/student-results.page';
import { TeacherCreateExamPage } from './pages/teacher/create-exam/teacher-create-exam.page';
import { TeacherCoursesPage } from './pages/teacher/courses/teacher-courses.page';
import { TeacherDashboardPage } from './pages/teacher/dashboard/teacher-dashboard.page';
import { TeacherExamsPage } from './pages/teacher/exams/teacher-exams.page';
import { TeacherQuestionBankPage } from './pages/teacher/question-bank/teacher-question-bank.page';
import { TeacherResultDetailPage } from './pages/teacher/result-detail/teacher-result-detail.page';
import { TeacherResultsPage } from './pages/teacher/results/teacher-results.page';

export const routes: Routes = [
  { path: 'login', component: LoginPage },
  {
    path: '',
    component: MainLayoutComponent,
    canActivate: [authGuard],
    children: [
      { path: 'manager/dashboard', component: ManagerDashboardPage, canActivate: [roleGuard], data: { roles: ['Manager'] } },
      { path: 'manager/teachers', component: ManagerUsersPage, canActivate: [roleGuard], data: { roles: ['Manager'], mode: 'teachers' } },
      { path: 'manager/students', component: ManagerUsersPage, canActivate: [roleGuard], data: { roles: ['Manager'], mode: 'students' } },
      { path: 'manager/courses', component: ManagerCoursesPage, canActivate: [roleGuard], data: { roles: ['Manager'] } },
      { path: 'manager/course-assignments', component: ManagerCourseAssignmentsPage, canActivate: [roleGuard], data: { roles: ['Manager'] } },
      {
        path: 'manager/exams',
        component: PlaceholderPage,
        canActivate: [roleGuard],
        data: { roles: ['Manager'], title: 'Sınavlar', description: 'Sınav takip alanı için sayfa iskeleti hazır.' },
      },
      { path: 'manager/results', component: ManagerResultsPage, canActivate: [roleGuard], data: { roles: ['Manager'] } },
      { path: 'manager/results/:studentExamId', component: ManagerResultDetailPage, canActivate: [roleGuard], data: { roles: ['Manager'] } },
      { path: 'teacher/dashboard', component: TeacherDashboardPage, canActivate: [roleGuard], data: { roles: ['Teacher'] } },
      { path: 'teacher/courses', component: TeacherCoursesPage, canActivate: [roleGuard], data: { roles: ['Teacher'] } },
      { path: 'teacher/question-bank', component: TeacherQuestionBankPage, canActivate: [roleGuard], data: { roles: ['Teacher'] } },
      { path: 'teacher/exams', component: TeacherExamsPage, canActivate: [roleGuard], data: { roles: ['Teacher'] } },
      { path: 'teacher/create-exam', component: TeacherCreateExamPage, canActivate: [roleGuard], data: { roles: ['Teacher'] } },
      { path: 'teacher/results', component: TeacherResultsPage, canActivate: [roleGuard], data: { roles: ['Teacher'] } },
      { path: 'teacher/results/:studentExamId', component: TeacherResultDetailPage, canActivate: [roleGuard], data: { roles: ['Teacher'] } },
      { path: 'student/dashboard', component: StudentDashboardPage, canActivate: [roleGuard], data: { roles: ['Student'] } },
      { path: 'student/courses', component: StudentCoursesPage, canActivate: [roleGuard], data: { roles: ['Student'] } },
      { path: 'student/exams', component: StudentExamsPage, canActivate: [roleGuard], data: { roles: ['Student'] } },
      { path: 'student/exams/:examId', component: StudentExamDetailPage, canActivate: [roleGuard], data: { roles: ['Student'] } },
      { path: 'student/results', component: StudentResultsPage, canActivate: [roleGuard], data: { roles: ['Student'] } },
      { path: 'student/results/:studentExamId', component: StudentResultDetailPage, canActivate: [roleGuard], data: { roles: ['Student'] } },
      { path: '', pathMatch: 'full', redirectTo: 'login' },
    ],
  },
  { path: '**', redirectTo: 'login' },
];
