import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FriendsListComponent } from '../../../../shared/components/friend-list/friends-list.component';
import { FallingLettersComponent } from '../../../auth/components/falling-letters/falling-letters.component';

@Component({
  selector: 'app-home',
  standalone: true,
  imports: [CommonModule, FriendsListComponent, FallingLettersComponent],
  templateUrl: './home.component.html',
  styleUrl: './home.component.scss'
})
export class HomeComponent {
}