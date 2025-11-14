package main

import "fmt"
import "time"

func main() {
	for index := range 10000 {
		time.Sleep(time.Second * 1)
		fmt.Print(time.Second * 1, index, "\n")
		//fmt.Print(index, "\n")
	}
}