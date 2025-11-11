package main

import "fmt"
import "time"

func output(c <-chan int) {
	for {
		var v = <-c;
		fmt.Print(v, "\n");
	}
}

func main() {
	c := make(chan int, 100)
	go output(c)
	for index := range 10000 {
		c <- index
		time.Sleep(1 * time.Second)
	}
}


