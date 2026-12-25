
import { Component} from '@angular/core';

import { GisMap } from './components/gis-map/gis-map';


@Component({
  selector: 'app-root',
  standalone: true,
  imports: [GisMap],
  templateUrl: './app.html',
  styleUrl: './app.scss'
  
})
export class App {
}
